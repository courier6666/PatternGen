using PatternGen.Core.Modeling.Parsing;

namespace PatternGen.Core.Patterns.Builder;

public sealed record BuilderPatternModel : PatternModel
{
    public const string TypeName = "Builder";

    public override string PatternType => TypeName;
}
