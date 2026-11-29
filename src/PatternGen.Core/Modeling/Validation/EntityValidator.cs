using System.Text.RegularExpressions;
using PatternGen.Core.Modeling.Model;

namespace PatternGen.Core.Modeling.Validation;

public sealed class EntityValidator
{
    private static readonly HashSet<string> AllowedPropertyModifiers = new(StringComparer.Ordinal)
    {
        "public", "private", "protected", "internal", "static", "virtual", "abstract"
    };

    private static readonly HashSet<string> AllowedMethodModifiers = new(StringComparer.Ordinal)
    {
        "public", "private", "protected", "internal", "static", "virtual", "abstract", "async"
    };

    private static readonly Regex IdentifierPattern = new(
        @"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$",
        RegexOptions.Compiled);

    public ValidationResult Validate(ModelRoot model)
    {
        var result = new ValidationResult();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 0; i < model.Entities.Count; i++)
        {
            var e = model.Entities[i];
            var path = $"entities[{i}]";

            if (string.IsNullOrWhiteSpace(e.Name) || !IdentifierPattern.IsMatch(e.Name))
            {
                result.Add(PgDiagnostic.Error(
                    PgErrorCode.EntityName,
                    $"Entity '{e.Name}' at {path} has an invalid name.",
                    path));
            }
            else if (!seen.Add(e.Name))
            {
                result.Add(PgDiagnostic.Error(
                    PgErrorCode.DuplicateEntity,
                    $"Duplicate entity '{e.Name}'.",
                    path));
            }

            foreach (var prop in e.Properties)
            {
                foreach (var m in prop.Modifiers)
                {
                    if (!AllowedPropertyModifiers.Contains(m))
                    {
                        result.Add(PgDiagnostic.Error(
                            PgErrorCode.EntityModifier,
                            $"Property '{e.Name}.{prop.Name}' has invalid modifier '{m}'.",
                            path));
                    }
                }
            }

            foreach (var method in e.Methods)
            {
                foreach (var m in method.Modifiers)
                {
                    if (!AllowedMethodModifiers.Contains(m))
                    {
                        result.Add(PgDiagnostic.Error(
                            PgErrorCode.EntityModifier,
                            $"Method '{e.Name}.{method.Name}' has invalid modifier '{m}'.",
                            path));
                    }
                }
            }
        }

        return result;
    }
}
