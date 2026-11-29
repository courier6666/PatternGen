using PatternGen.Core.Modeling.Model;

namespace PatternGen.Core.Modeling.Parsing;

public interface IPatternModelParser
{
    string PatternType { get; }

    PatternParseResult Parse(PatternSpec spec);
}
