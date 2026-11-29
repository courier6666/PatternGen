using PatternGen.Core.Modeling.Parsing;

namespace PatternGen.Core.Patterns.FactoryMethod;

public sealed record FactoryMethodPatternModel : PatternModel
{
    public const string TypeName = "FactoryMethod";

    public override string PatternType => TypeName;
}
