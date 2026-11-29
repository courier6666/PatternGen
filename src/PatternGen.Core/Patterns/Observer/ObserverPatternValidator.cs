using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns.Observer;

public sealed class ObserverPatternValidator : IPatternValidator
{
    public string PatternType => ObserverPatternModel.TypeName;

    public ValidationResult Validate(PatternModel model, ModelContext ctx)
    {
        var result = new ValidationResult();
        PatternChecks.TypeNames(model, result, "subject", "observer", "concreteObservers");
        PatternChecks.Identifiers(model, result, "notifyMethod");
        PatternChecks.NotReserved(model, result, "notifyMethod", "Subscribe", "Unsubscribe", "Update");
        PatternChecks.CollectionType(model, result, "collectionType");
        PatternChecks.Distinct(model, result, "concreteObservers", "subject", "observer");
        return result;
    }
}
