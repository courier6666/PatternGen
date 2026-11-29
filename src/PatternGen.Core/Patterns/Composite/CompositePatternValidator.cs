using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns.Composite;

public sealed class CompositePatternValidator : IPatternValidator
{
    public string PatternType => CompositePatternModel.TypeName;

    public ValidationResult Validate(PatternModel model, ModelContext ctx)
    {
        var result = new ValidationResult();
        PatternChecks.TypeNames(model, result, "component", "leaf", "composite");
        PatternChecks.Identifiers(model, result, "operationMethod");
        PatternChecks.NotReserved(model, result, "operationMethod", "Add", "Remove", "Children");
        PatternChecks.CollectionType(model, result, "collectionType");
        return result;
    }
}
