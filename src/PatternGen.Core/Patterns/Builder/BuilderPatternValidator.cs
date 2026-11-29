using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns.Builder;

public sealed class BuilderPatternValidator : IPatternValidator
{
    public string PatternType => BuilderPatternModel.TypeName;

    public ValidationResult Validate(PatternModel model, ModelContext ctx)
    {
        var result = new ValidationResult();
        PatternChecks.TypeNames(model, result, "product", "builder");
        PatternChecks.Identifiers(model, result, "buildMethod");

        if (model.Options.TryGetValue("generateWithMethods", out var g) && g is true
            && model.Roles.TryGetValue("product", out var p) && p is string product
            && (!ctx.TryGetEntity(product, out var entity) || entity.Properties.Count == 0))
        {
            result.Add(PgDiagnostic.Warning(
                PgErrorCode.InvalidOptionValue,
                $"Builder: generateWithMethods is on, but the model declares no properties for '{product}', so no With… methods are generated."));
        }
        return result;
    }
}
