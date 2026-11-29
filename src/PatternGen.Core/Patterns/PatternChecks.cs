using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns;

/// <summary>Checks shared by the pattern validators: names that end up in generated C#.</summary>
public static class PatternChecks
{
    /// <summary>Collection types that have Add and Remove, with the namespace each needs.</summary>
    public static IReadOnlyDictionary<string, string> CollectionTypes { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["List"] = "System.Collections.Generic",
        ["HashSet"] = "System.Collections.Generic",
        ["Collection"] = "System.Collections.ObjectModel",
        ["ObservableCollection"] = "System.Collections.ObjectModel"
    };

    /// <summary>The usings plus the one the collection type needs, if it is missing.</summary>
    public static IReadOnlyList<string> WithCollectionUsing(IReadOnlyList<string> usings, string collectionType)
    {
        if (!CollectionTypes.TryGetValue(collectionType, out var ns) || usings.Contains(ns, StringComparer.Ordinal))
            return usings;
        return usings.Append(ns).ToList();
    }

    /// <summary>Every role value (string or list of strings) must be a valid type name.</summary>
    public static void TypeNames(PatternModel model, ValidationResult result, params string[] roles)
    {
        foreach (var role in roles)
        {
            if (!model.Roles.TryGetValue(role, out var value)) continue;
            var names = value switch
            {
                string s => new[] { s },
                IEnumerable<object?> list => list.OfType<string>().ToArray(),
                _ => Array.Empty<string>()
            };
            foreach (var name in names.Where(n => !CSharpNames.IsTypeName(n)))
                result.Add(PgDiagnostic.Error(
                    PgErrorCode.InvalidIdentifier,
                    $"{model.PatternType}: role '{role}' value '{name}' is not a valid C# type name."));
        }
    }

    /// <summary>Every option value must be a valid C# identifier (method or property names).</summary>
    public static void Identifiers(PatternModel model, ValidationResult result, params string[] options)
    {
        foreach (var option in options)
        {
            if (model.Options.TryGetValue(option, out var value) && value is string s && !CSharpNames.IsIdentifier(s))
                result.Add(PgDiagnostic.Error(
                    PgErrorCode.InvalidIdentifier,
                    $"{model.PatternType}: option '{option}' value '{s}' is not a valid C# identifier."));
        }
    }

    public static void CollectionType(PatternModel model, ValidationResult result, string option)
    {
        if (model.Options.TryGetValue(option, out var value) && value is string s && !CollectionTypes.ContainsKey(s))
            result.Add(PgDiagnostic.Error(
                PgErrorCode.InvalidOptionValue,
                $"{model.PatternType}: option '{option}' value '{s}' is not supported. Use one of: {string.Join(", ", CollectionTypes.Keys)} (the generated code calls Add and Remove)."));
    }

    /// <summary>An option value must not collide with a member the template generates itself.</summary>
    public static void NotReserved(PatternModel model, ValidationResult result, string option, params string[] reserved)
    {
        if (model.Options.TryGetValue(option, out var value) && value is string s && reserved.Contains(s, StringComparer.Ordinal))
            result.Add(PgDiagnostic.Error(
                PgErrorCode.InvalidOptionValue,
                $"{model.PatternType}: option '{option}' cannot be '{s}'; the generated code already declares a member with that name."));
    }

    /// <summary>Two roles must name different types (e.g. a concrete class and the interface it implements).</summary>
    public static void Distinct(PatternModel model, ValidationResult result, string listRole, params string[] otherRoles)
    {
        if (!model.Roles.TryGetValue(listRole, out var value) || value is not IEnumerable<object?> list) return;
        var others = otherRoles.Select(r => model.Roles.TryGetValue(r, out var v) ? v as string : null).Where(v => v is not null).ToHashSet();
        foreach (var name in list.OfType<string>())
        {
            if (others.Contains(name))
                result.Add(PgDiagnostic.Error(
                    PgErrorCode.InvalidOptionValue,
                    $"{model.PatternType}: '{name}' in role '{listRole}' is already used by another role."));
        }
        foreach (var dup in list.OfType<string>().GroupBy(n => n).Where(g => g.Count() > 1))
            result.Add(PgDiagnostic.Error(
                PgErrorCode.InvalidOptionValue,
                $"{model.PatternType}: '{dup.Key}' appears more than once in role '{listRole}'."));
    }
}
