using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns.Composite;

public sealed class CompositePatternParser : IPatternModelParser
{
    private const string Pattern = CompositePatternModel.TypeName;

    private static readonly HashSet<string> AllowedRoles = new(StringComparer.Ordinal)
        { "component", "leaf", "composite" };

    private static readonly HashSet<string> AllowedOptions = new(StringComparer.Ordinal)
        { "operationMethod", "collectionType" };

    private static readonly HashSet<string> AllowedConstraints = new(StringComparer.Ordinal);

    public string PatternType => Pattern;

    public PatternParseResult Parse(PatternSpec spec)
    {
        var diagnostics = new ValidationResult();

        PatternSpecReader.CheckAllowedKeys(spec.Roles, AllowedRoles, "role", Pattern, diagnostics);
        PatternSpecReader.CheckAllowedKeys(spec.Options, AllowedOptions, "option", Pattern, diagnostics);
        PatternSpecReader.CheckAllowedKeys(spec.Constraints, AllowedConstraints, "constraint", Pattern, diagnostics);

        var component = PatternSpecReader.ReadRequiredString(spec.Roles, "component", "role", Pattern, diagnostics);
        var leaf = PatternSpecReader.ReadRequiredString(spec.Roles, "leaf", "role", Pattern, diagnostics);
        var composite = PatternSpecReader.ReadRequiredString(spec.Roles, "composite", "role", Pattern, diagnostics);
        var operationMethod = PatternSpecReader.ReadString(spec.Options, "operationMethod", "option", diagnostics) ?? "Operation";
        var collectionType = PatternSpecReader.ReadString(spec.Options, "collectionType", "option", diagnostics) ?? "List";

        if (diagnostics.HasErrors)
            return PatternParseResult.Fail(diagnostics);

        return PatternParseResult.Ok(new CompositePatternModel
        {
            Target = string.IsNullOrEmpty(spec.Target) ? component! : spec.Target,
            Usings = PatternChecks.WithCollectionUsing(spec.Usings, collectionType),
            Roles = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["component"] = component,
                ["leaf"] = leaf,
                ["composite"] = composite
            },
            Options = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["operationMethod"] = operationMethod,
                ["collectionType"] = collectionType
            }
        });
    }
}
