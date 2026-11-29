using PatternGen.Core.Modeling.Parsing;

namespace PatternGen.Core.Modeling.Validation;

public interface IPatternValidator
{
    string PatternType { get; }

    ValidationResult Validate(PatternModel model, ModelContext ctx);
}
