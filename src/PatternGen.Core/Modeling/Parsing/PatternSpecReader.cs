using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Modeling.Parsing;

public static class PatternSpecReader
{
    public static void CheckAllowedKeys(
        IReadOnlyDictionary<string, object?> dict,
        HashSet<string> allowed,
        string kind,
        string patternType,
        ValidationResult diagnostics)
    {
        foreach (var key in dict.Keys)
        {
            if (!allowed.Contains(key))
            {
                diagnostics.Add(PgDiagnostic.Error(
                    PgErrorCode.PatternKeyNotAllowed,
                    $"Unknown {kind} '{key}' for pattern {patternType}. Allowed: {string.Join(", ", allowed)}."));
            }
        }
    }

    public static string? ReadRequiredString(
        IReadOnlyDictionary<string, object?> dict,
        string key,
        string kind,
        string patternType,
        ValidationResult diagnostics)
    {
        if (!dict.TryGetValue(key, out var v) || v is null)
        {
            diagnostics.Add(PgDiagnostic.Error(
                PgErrorCode.PatternKeyMissing,
                $"Missing required {kind} '{key}' for pattern {patternType}."));
            return null;
        }
        if (v is string s) return s;
        diagnostics.Add(PgDiagnostic.Error(
            PgErrorCode.PatternKeyType,
            $"{kind} '{key}' must be a string, got {v.GetType().Name}."));
        return null;
    }

    public static string? ReadString(
        IReadOnlyDictionary<string, object?> dict,
        string key,
        string kind,
        ValidationResult diagnostics)
    {
        if (!dict.TryGetValue(key, out var v) || v is null) return null;
        if (v is string s) return s;
        diagnostics.Add(PgDiagnostic.Error(
            PgErrorCode.PatternKeyType,
            $"{kind} '{key}' must be a string, got {v.GetType().Name}."));
        return null;
    }

    public static IReadOnlyList<string> ReadStringList(
        IReadOnlyDictionary<string, object?> dict,
        string key,
        string kind,
        ValidationResult diagnostics)
    {
        if (!dict.TryGetValue(key, out var v) || v is null) return Array.Empty<string>();
        if (v is IEnumerable<object?> list)
        {
            var result = new List<string>();
            foreach (var item in list)
            {
                if (item is string s) { result.Add(s); continue; }
                diagnostics.Add(PgDiagnostic.Error(
                    PgErrorCode.PatternKeyType,
                    $"{kind} '{key}' must be a list of strings."));
                return Array.Empty<string>();
            }
            return result;
        }
        diagnostics.Add(PgDiagnostic.Error(
            PgErrorCode.PatternKeyType,
            $"{kind} '{key}' must be a list of strings, got {v.GetType().Name}."));
        return Array.Empty<string>();
    }

    public static bool? ReadBool(
        IReadOnlyDictionary<string, object?> dict,
        string key,
        string kind,
        ValidationResult diagnostics)
    {
        if (!dict.TryGetValue(key, out var v) || v is null) return null;
        if (v is bool b) return b;
        diagnostics.Add(PgDiagnostic.Error(
            PgErrorCode.PatternKeyType,
            $"{kind} '{key}' must be a boolean, got {v.GetType().Name}."));
        return null;
    }
}
