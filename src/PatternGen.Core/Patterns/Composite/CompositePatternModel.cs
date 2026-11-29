using PatternGen.Core.Modeling.Parsing;

namespace PatternGen.Core.Patterns.Composite;

public sealed record CompositePatternModel : PatternModel
{
    public const string TypeName = "Composite";

    public override string PatternType => TypeName;
}
