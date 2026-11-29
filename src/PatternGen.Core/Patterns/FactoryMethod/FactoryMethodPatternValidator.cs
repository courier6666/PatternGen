using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns.FactoryMethod;

public sealed class FactoryMethodPatternValidator : IPatternValidator
{
    public string PatternType => FactoryMethodPatternModel.TypeName;

    public ValidationResult Validate(PatternModel model, ModelContext ctx)
    {
        var result = new ValidationResult();
        PatternChecks.TypeNames(model, result, "creator", "product", "concreteCreators");
        PatternChecks.Identifiers(model, result, "factoryMethod");
        PatternChecks.Distinct(model, result, "concreteCreators", "creator", "product");
        return result;
    }
}
