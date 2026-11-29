using System.Globalization;
using System.Text;

namespace PatternGen.Core.Generation.Evaluator;

/// <summary>
/// Formatting helpers usable in placeholders: <c>{{camel options.strategyProperty}}</c>.
/// They only change how a value is printed; they carry no pattern logic.
/// </summary>
public static class TemplateHelpers
{
    private static readonly Dictionary<string, Func<object?, string>> Helpers = new(StringComparer.Ordinal)
    {
        ["camel"] = v => ChangeFirst(Format(v), char.ToLowerInvariant),
        ["pascal"] = v => ChangeFirst(Format(v), char.ToUpperInvariant),
        ["lower"] = v => Format(v).ToLowerInvariant(),
        ["upper"] = v => Format(v).ToUpperInvariant(),
        ["literal"] = Literal
    };

    public static IReadOnlyCollection<string> Names => Helpers.Keys;

    public static bool IsKnown(string name) => Helpers.ContainsKey(name);

    public static string Apply(string? helper, object? value)
        => helper is null ? Format(value) : Helpers[helper](value);

    public static string Format(object? value) => value switch
    {
        null => string.Empty,
        string s => s,
        bool b => b ? "true" : "false",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };

    private static string ChangeFirst(string s, Func<char, char> change)
        => s.Length == 0 ? s : change(s[0]) + s.Substring(1);

    /// <summary>A C# literal: strings are quoted and escaped, numbers and booleans are printed as is.</summary>
    private static string Literal(object? value)
    {
        if (value is null) return "null";
        if (value is bool or IFormattable) return Format(value);

        var s = Format(value);
        var sb = new StringBuilder(s.Length + 2).Append('"');
        foreach (var c in s)
        {
            sb.Append(c switch
            {
                '"' => "\\\"",
                '\\' => "\\\\",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                '\0' => "\\0",
                _ => c.ToString()
            });
        }
        return sb.Append('"').ToString();
    }
}
