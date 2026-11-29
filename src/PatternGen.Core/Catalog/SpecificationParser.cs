using System.Text.RegularExpressions;

namespace PatternGen.Core.Catalog;

public static class SpecificationParser
{
    private static readonly Regex CallPattern = new(
        @"^\s*(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*\(\s*(?<args>[^)]*)\)\s*$",
        RegexOptions.Compiled);

    public static SpecificationCheck Parse(string input)
    {
        var match = CallPattern.Match(input);
        if (!match.Success)
            throw new CatalogLoadException($"Invalid specification expression: '{input}'.");

        var name = match.Groups["name"].Value;
        var argsRaw = match.Groups["args"].Value.Trim();
        var args = argsRaw.Length == 0
            ? Array.Empty<string>()
            : argsRaw.Split(',').Select(a => StripQuotes(a.Trim())).ToArray();

        return new SpecificationCheck(name, args);
    }

    private static string StripQuotes(string s)
    {
        if (s.Length >= 2 && s[0] == '"' && s[s.Length - 1] == '"')
            return s.Substring(1, s.Length - 2);
        return s;
    }
}
