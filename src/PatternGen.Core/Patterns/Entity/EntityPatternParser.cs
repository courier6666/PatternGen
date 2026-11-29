using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns.Entity;

/// <summary>
/// "Entity" turns the target entity's definition (properties, methods, base types, attributes) into code.
/// It has no roles; the target is the entity.
/// </summary>
public sealed class EntityPatternParser : IPatternModelParser
{
    private const string Pattern = EntityPatternModel.TypeName;

    private static readonly IReadOnlyDictionary<string, string> Accessors = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["set"] = "get; set;",
        ["init"] = "get; init;",
        ["none"] = "get;"
    };

    private static readonly HashSet<string> AllowedOptions = new(StringComparer.Ordinal) { "setter" };

    public string PatternType => Pattern;

    public PatternParseResult Parse(PatternSpec spec)
    {
        var diagnostics = new ValidationResult();

        PatternSpecReader.CheckAllowedKeys(spec.Roles, new HashSet<string>(), "role", Pattern, diagnostics);
        PatternSpecReader.CheckAllowedKeys(spec.Options, AllowedOptions, "option", Pattern, diagnostics);
        PatternSpecReader.CheckAllowedKeys(spec.Constraints, new HashSet<string>(), "constraint", Pattern, diagnostics);

        if (string.IsNullOrEmpty(spec.Target))
            diagnostics.Add(PgDiagnostic.Error(PgErrorCode.TargetMissing, "Entity: 'target' must name the entity to generate."));

        var setter = PatternSpecReader.ReadString(spec.Options, "setter", "option", diagnostics) ?? "set";
        if (!Accessors.ContainsKey(setter))
            diagnostics.Add(PgDiagnostic.Error(
                PgErrorCode.InvalidOptionValue,
                $"Entity: option 'setter' value '{setter}' is not supported. Use one of: {string.Join(", ", Accessors.Keys)}."));

        if (diagnostics.HasErrors)
            return PatternParseResult.Fail(diagnostics);

        return PatternParseResult.Ok(new EntityPatternModel
        {
            Target = spec.Target,
            Usings = spec.Usings,
            // The entity is exposed as a role so specification predicates can refer to it.
            Roles = new Dictionary<string, object?>(StringComparer.Ordinal) { ["entity"] = spec.Target },
            Options = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["setter"] = setter,
                ["accessors"] = Accessors[setter]
            }
        });
    }
}
