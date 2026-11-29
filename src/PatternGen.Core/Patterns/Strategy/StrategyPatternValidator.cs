using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns.Strategy;

public sealed class StrategyPatternValidator : IPatternValidator
{
    public string PatternType => StrategyPatternModel.TypeName;

    public ValidationResult Validate(PatternModel model, ModelContext ctx)
    {
        var result = new ValidationResult();
        PatternChecks.TypeNames(model, result, "context", "strategy", "concreteStrategies");
        PatternChecks.Identifiers(model, result, "strategyProperty", "strategyMethod");
        PatternChecks.Distinct(model, result, "concreteStrategies", "context", "strategy");

        if (model.Options.TryGetValue("strategyReturnType", out var rt) && rt is string returnType
            && !CSharpNames.IsReturnType(returnType))
        {
            result.Add(PgDiagnostic.Error(
                PgErrorCode.InvalidOptionValue,
                $"Strategy: option 'strategyReturnType' value '{returnType}' is not a valid C# type."));
        }
        return result;
    }
}
