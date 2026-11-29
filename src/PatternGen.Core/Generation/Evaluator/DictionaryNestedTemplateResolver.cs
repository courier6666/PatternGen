using PatternGen.Core.Generation.Ast;

namespace PatternGen.Core.Generation.Evaluator;

public sealed class DictionaryNestedTemplateResolver : INestedTemplateResolver
{
    private readonly IReadOnlyDictionary<string, TemplateTree> _map;

    public DictionaryNestedTemplateResolver(IReadOnlyDictionary<string, TemplateTree> map)
    {
        _map = map;
    }

    public bool TryResolve(string name, out TemplateTree tree)
        => _map.TryGetValue(name, out tree!);

    public static DictionaryNestedTemplateResolver Empty { get; } =
        new(new Dictionary<string, TemplateTree>());
}
