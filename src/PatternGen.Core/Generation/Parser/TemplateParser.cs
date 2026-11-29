using System.Text;
using System.Text.RegularExpressions;
using PatternGen.Core.Generation.Ast;
using PatternGen.Core.Generation.Evaluator;

namespace PatternGen.Core.Generation.Parser;

public sealed class TemplateParser
{
    private static readonly Regex StandaloneLine = new(
        @"(?<=^|\n)[ \t]*(\{\{[#/>][^{}]*\}\})[ \t]*(\r?\n|$)",
        RegexOptions.Compiled);

    private static readonly Regex PathPattern = new(
        @"^(this|@index|@first|@last|[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*)$",
        RegexOptions.Compiled);

    public TemplateTree Parse(string source)
    {
        var normalized = StandaloneLine.Replace(source, m => m.Groups[1].Value);
        var tokens = Tokenize(normalized);
        var (nodes, consumed) = ParseNodes(tokens, 0, expectedCloser: null);
        if (consumed != tokens.Count)
        {
            var leftover = tokens[consumed];
            throw new TemplateParseException(
                $"Unexpected closing tag '{leftover.Raw}'.", leftover.Line, leftover.Column);
        }
        return new TemplateTree(nodes);
    }

    private (IReadOnlyList<TemplateNode> nodes, int consumed) ParseNodes(
        IReadOnlyList<Token> tokens,
        int start,
        string? expectedCloser)
    {
        var nodes = new List<TemplateNode>();
        int i = start;

        while (i < tokens.Count)
        {
            var tok = tokens[i];
            switch (tok.Kind)
            {
                case TokenKind.Text:
                    if (tok.Content.Length > 0)
                        nodes.Add(new TextNode(tok.Content));
                    i++;
                    break;

                case TokenKind.Placeholder:
                    nodes.Add(ParsePlaceholder(tok));
                    i++;
                    break;

                case TokenKind.Partial:
                    if (string.IsNullOrEmpty(tok.Content))
                        throw new TemplateParseException(
                            "Partial reference '{{> ...}}' is missing a name.", tok.Line, tok.Column);
                    nodes.Add(new NestedTemplate(tok.Content));
                    i++;
                    break;

                case TokenKind.IfOpen:
                case TokenKind.UnlessOpen:
                {
                    RequirePath(tok);
                    var negate = tok.Kind == TokenKind.UnlessOpen;
                    var (body, next) = ParseNodes(tokens, i + 1, negate ? "unless" : "if");
                    nodes.Add(new IfBlock(tok.Content, body, negate));
                    i = next;
                    break;
                }

                case TokenKind.EachOpen:
                {
                    RequirePath(tok);
                    var (body, next) = ParseNodes(tokens, i + 1, "each");
                    nodes.Add(new LoopBlock(tok.Content, body));
                    i = next;
                    break;
                }

                case TokenKind.IfClose:
                case TokenKind.UnlessClose:
                case TokenKind.EachClose:
                {
                    var closer = tok.Kind switch
                    {
                        TokenKind.IfClose => "if",
                        TokenKind.UnlessClose => "unless",
                        _ => "each"
                    };
                    if (expectedCloser is null)
                        throw new TemplateParseException(
                            $"Unexpected '{{{{/{closer}}}}}' with no matching open tag.",
                            tok.Line, tok.Column);
                    if (expectedCloser != closer)
                        throw new TemplateParseException(
                            $"Expected '{{{{/{expectedCloser}}}}}' but found '{{{{/{closer}}}}}'.",
                            tok.Line, tok.Column);
                    return (nodes, i + 1);
                }
            }
        }

        if (expectedCloser is not null)
            throw new TemplateParseException($"Missing closing tag '{{{{/{expectedCloser}}}}}'.");

        return (nodes, i);
    }

    private static PlaceholderNode ParsePlaceholder(Token tok)
    {
        var parts = tok.Content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2)
        {
            if (!TemplateHelpers.IsKnown(parts[0]))
                throw new TemplateParseException(
                    $"Unknown helper '{parts[0]}' in '{tok.Raw}'. Known helpers: {string.Join(", ", TemplateHelpers.Names)}.",
                    tok.Line, tok.Column);
            RequirePath(tok with { Content = parts[1] });
            return new PlaceholderNode(parts[1], parts[0]);
        }

        RequirePath(tok);
        return new PlaceholderNode(tok.Content);
    }

    private static void RequirePath(Token tok)
    {
        if (!PathPattern.IsMatch(tok.Content))
            throw new TemplateParseException(
                $"Invalid path expression '{tok.Content}' in '{tok.Raw}'.",
                tok.Line, tok.Column);
    }

    private static IReadOnlyList<Token> Tokenize(string source)
    {
        var tokens = new List<Token>();
        var text = new StringBuilder();
        int line = 1, column = 1;
        int i = 0;

        while (i < source.Length)
        {
            if (i + 1 < source.Length && source[i] == '{' && source[i + 1] == '{')
            {
                if (text.Length > 0)
                {
                    tokens.Add(new Token(TokenKind.Text, text.ToString(), text.ToString(), 0, 0));
                    text.Clear();
                }

                int tagStartLine = line, tagStartColumn = column;
                int closeIdx = source.IndexOf("}}", i + 2, StringComparison.Ordinal);
                if (closeIdx < 0)
                    throw new TemplateParseException("Unterminated '{{' tag.", line, column);

                var raw = source.Substring(i, closeIdx + 2 - i);
                var inner = source.Substring(i + 2, closeIdx - (i + 2)).Trim();
                tokens.Add(BuildTagToken(inner, raw, tagStartLine, tagStartColumn));

                for (int k = i; k < closeIdx + 2; k++) Advance(source[k], ref line, ref column);
                i = closeIdx + 2;
            }
            else
            {
                text.Append(source[i]);
                Advance(source[i], ref line, ref column);
                i++;
            }
        }

        if (text.Length > 0)
            tokens.Add(new Token(TokenKind.Text, text.ToString(), text.ToString(), 0, 0));

        return tokens;
    }

    private static Token BuildTagToken(string inner, string raw, int line, int column)
    {
        if (inner.StartsWith("#if", StringComparison.Ordinal))
            return new Token(TokenKind.IfOpen, inner.Substring(3).Trim(), raw, line, column);
        if (inner.StartsWith("#each", StringComparison.Ordinal))
            return new Token(TokenKind.EachOpen, inner.Substring(5).Trim(), raw, line, column);
        if (inner.StartsWith("#unless", StringComparison.Ordinal))
            return new Token(TokenKind.UnlessOpen, inner.Substring(7).Trim(), raw, line, column);
        if (inner.StartsWith("/if", StringComparison.Ordinal))
            return new Token(TokenKind.IfClose, string.Empty, raw, line, column);
        if (inner.StartsWith("/unless", StringComparison.Ordinal))
            return new Token(TokenKind.UnlessClose, string.Empty, raw, line, column);
        if (inner.StartsWith("/each", StringComparison.Ordinal))
            return new Token(TokenKind.EachClose, string.Empty, raw, line, column);
        if (inner.StartsWith(">", StringComparison.Ordinal))
            return new Token(TokenKind.Partial, inner.Substring(1).Trim(), raw, line, column);
        return new Token(TokenKind.Placeholder, inner, raw, line, column);
    }

    private static void Advance(char c, ref int line, ref int column)
    {
        if (c == '\n') { line++; column = 1; }
        else { column++; }
    }

    private enum TokenKind
    {
        Text,
        Placeholder,
        IfOpen,
        IfClose,
        UnlessOpen,
        UnlessClose,
        EachOpen,
        EachClose,
        Partial
    }

    private sealed record Token(TokenKind Kind, string Content, string Raw, int Line, int Column);
}
