using PatternGen.Core.Modeling.Parsing;

namespace PatternGen.Core.Patterns.Strategy;

public sealed record StrategyPatternModel : PatternModel
{
    public const string TypeName = "Strategy";

    public override string PatternType => TypeName;
}
