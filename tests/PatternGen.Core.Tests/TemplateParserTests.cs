using PatternGen.Core.Generation.Ast;
using PatternGen.Core.Generation.Parser;

namespace PatternGen.Core.Tests;

public class TemplateParserTests
{
    private static readonly TemplateParser Parser = new();

    [Fact]
    public void Parses_plain_text()
    {
        var tree = Parser.Parse("hello world");

        var node = Assert.Single(tree.Nodes);
        Assert.Equal(new TextNode("hello world"), node);
    }

    [Fact]
    public void Parses_placeholder()
    {
        var tree = Parser.Parse("Hello {{roles.subject}}!");

        Assert.Collection(tree.Nodes,
            n => Assert.Equal(new TextNode("Hello "), n),
            n => Assert.Equal(new PlaceholderNode("roles.subject"), n),
            n => Assert.Equal(new TextNode("!"), n));
    }

    [Fact]
    public void Parses_if_block()
    {
        var tree = Parser.Parse("A{{#if flag}}B{{/if}}C");

        Assert.Collection(tree.Nodes,
            n => Assert.Equal(new TextNode("A"), n),
            n =>
            {
                var ifBlock = Assert.IsType<IfBlock>(n);
                Assert.Equal("flag", ifBlock.Path);
                Assert.Equal(new TextNode("B"), Assert.Single(ifBlock.Body));
            },
            n => Assert.Equal(new TextNode("C"), n));
    }

    [Fact]
    public void Parses_each_block()
    {
        var tree = Parser.Parse("{{#each items}}x{{/each}}");

        var loop = Assert.IsType<LoopBlock>(Assert.Single(tree.Nodes));
        Assert.Equal("items", loop.Path);
        Assert.Equal(new TextNode("x"), Assert.Single(loop.Body));
    }

    [Fact]
    public void Parses_partial()
    {
        var tree = Parser.Parse("header {{> body}} footer");

        Assert.Collection(tree.Nodes,
            n => Assert.Equal(new TextNode("header "), n),
            n => Assert.Equal(new NestedTemplate("body"), n),
            n => Assert.Equal(new TextNode(" footer"), n));
    }

    [Fact]
    public void Standalone_block_tag_lines_are_stripped()
    {
        var source = "A\n{{#if flag}}\nB\n{{/if}}\nC";

        var tree = Parser.Parse(source);

        Assert.Collection(tree.Nodes,
            n => Assert.Equal(new TextNode("A\n"), n),
            n =>
            {
                var ifBlock = Assert.IsType<IfBlock>(n);
                Assert.Equal(new TextNode("B\n"), Assert.Single(ifBlock.Body));
            },
            n => Assert.Equal(new TextNode("C"), n));
    }

    [Fact]
    public void Nested_blocks_parse_correctly()
    {
        var tree = Parser.Parse("{{#each xs}}{{#if this}}{{this}}{{/if}}{{/each}}");

        var loop = Assert.IsType<LoopBlock>(Assert.Single(tree.Nodes));
        var inner = Assert.IsType<IfBlock>(Assert.Single(loop.Body));
        Assert.Equal(new PlaceholderNode("this"), Assert.Single(inner.Body));
    }

    [Fact]
    public void Unclosed_mustache_throws()
    {
        var ex = Assert.Throws<TemplateParseException>(() => Parser.Parse("A {{roles.subject"));
        Assert.Contains("Unterminated", ex.Message);
    }

    [Fact]
    public void Mismatched_block_throws()
    {
        Assert.Throws<TemplateParseException>(() => Parser.Parse("{{#if a}}x{{/each}}"));
    }

    [Fact]
    public void Dangling_close_tag_throws()
    {
        Assert.Throws<TemplateParseException>(() => Parser.Parse("x{{/if}}"));
    }

    [Fact]
    public void Missing_close_tag_throws()
    {
        Assert.Throws<TemplateParseException>(() => Parser.Parse("{{#if a}}body"));
    }

    [Fact]
    public void Invalid_path_throws()
    {
        Assert.Throws<TemplateParseException>(() => Parser.Parse("{{1bad}}"));
    }

    [Fact]
    public void Partial_without_name_throws()
    {
        Assert.Throws<TemplateParseException>(() => Parser.Parse("{{> }}"));
    }
}
