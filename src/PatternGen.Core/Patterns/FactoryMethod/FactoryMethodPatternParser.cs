using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns.FactoryMethod;

public sealed class FactoryMethodPatternParser : IPatternModelParser
{
    private const string Pattern = FactoryMethodPatternModel.TypeName;

    private static readonly HashSet<string> AllowedRoles = new(StringComparer.Ordinal)
        { "creator", "product", "concreteCreators" };

    private static readonly HashSet<string> AllowedOptions = new(StringComparer.Ordinal)
        { "factoryMethod" };

    private static readonly HashSet<string> AllowedConstraints = new(StringComparer.Ordinal);

    public string PatternType => Pattern;

    public PatternParseResult Parse(PatternSpec spec)
    {
        var diagnostics = new ValidationResult();

        PatternSpecReader.CheckAllowedKeys(spec.Roles, AllowedRoles, "role", Pattern, diagnostics);
        PatternSpecReader.CheckAllowedKeys(spec.Options, AllowedOptions, "option", Pattern, diagnostics);
        PatternSpecReader.CheckAllowedKeys(spec.Constraints, AllowedConstraints, "constraint", Pattern, diagnostics);

        var creator = PatternSpecReader.ReadRequiredString(spec.Roles, "creator", "role", Pattern, diagnostics);
        var product = PatternSpecReader.ReadRequiredString(spec.Roles, "product", "role", Pattern, diagnostics);
        var concreteCreators = PatternSpecReader.ReadStringList(spec.Roles, "concreteCreators", "role", diagnostics);
        var factoryMethod = PatternSpecReader.ReadString(spec.Options, "factoryMethod", "option", diagnostics) ?? "Create";

        if (diagnostics.HasErrors)
            return PatternParseResult.Fail(diagnostics);

        return PatternParseResult.Ok(new FactoryMethodPatternModel
        {
            Target = string.IsNullOrEmpty(spec.Target) ? creator! : spec.Target,
            Usings = spec.Usings,
            Roles = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["creator"] = creator,
                ["product"] = product,
                ["concreteCreators"] = concreteCreators.Cast<object?>().ToList()
            },
            Options = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["factoryMethod"] = factoryMethod
            }
        });
    }
}
