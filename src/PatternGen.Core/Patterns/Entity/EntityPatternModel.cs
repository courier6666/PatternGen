using PatternGen.Core.Modeling.Parsing;

namespace PatternGen.Core.Patterns.Entity;

public sealed record EntityPatternModel : PatternModel
{
    public const string TypeName = "Entity";

    public override string PatternType => TypeName;
}
