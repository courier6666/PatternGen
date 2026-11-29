using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns.Builder;

public sealed class BuilderPatternParser : IPatternModelParser
{
    private const string Pattern = BuilderPatternModel.TypeName;

    private static readonly HashSet<string> AllowedRoles = new(StringComparer.Ordinal)
        { "product", "builder" };

    private static readonly HashSet<string> AllowedOptions = new(StringComparer.Ordinal)
        { "buildMethod", "generateWithMethods" };

    private static readonly HashSet<string> AllowedConstraints = new(StringComparer.Ordinal)
        { "productMustExist" };

    public string PatternType => Pattern;

    public PatternParseResult Parse(PatternSpec spec)
    {
        var diagnostics = new ValidationResult();

        PatternSpecReader.CheckAllowedKeys(spec.Roles, AllowedRoles, "role", Pattern, diagnostics);
        PatternSpecReader.CheckAllowedKeys(spec.Options, AllowedOptions, "option", Pattern, diagnostics);
        PatternSpecReader.CheckAllowedKeys(spec.Constraints, AllowedConstraints, "constraint", Pattern, diagnostics);

        var product = PatternSpecReader.ReadRequiredString(spec.Roles, "product", "role", Pattern, diagnostics);
        var builder = PatternSpecReader.ReadRequiredString(spec.Roles, "builder", "role", Pattern, diagnostics);
        var buildMethod = PatternSpecReader.ReadString(spec.Options, "buildMethod", "option", diagnostics) ?? "Build";
        var withMethods = PatternSpecReader.ReadBool(spec.Options, "generateWithMethods", "option", diagnostics) ?? false;
        var productMustExist = PatternSpecReader.ReadBool(spec.Constraints, "productMustExist", "constraint", diagnostics) ?? false;

        if (diagnostics.HasErrors)
            return PatternParseResult.Fail(diagnostics);

        return PatternParseResult.Ok(new BuilderPatternModel
        {
            Target = string.IsNullOrEmpty(spec.Target) ? product! : spec.Target,
            Usings = spec.Usings,
            Roles = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["product"] = product,
                ["builder"] = builder
            },
            Options = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["buildMethod"] = buildMethod,
                ["generateWithMethods"] = withMethods
            },
            Constraints = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["productMustExist"] = productMustExist
            }
        });
    }
}
