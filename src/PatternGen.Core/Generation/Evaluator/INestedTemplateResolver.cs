using PatternGen.Core.Generation.Ast;

namespace PatternGen.Core.Generation.Evaluator;

public interface INestedTemplateResolver
{
    bool TryResolve(string name, out TemplateTree tree);
}
