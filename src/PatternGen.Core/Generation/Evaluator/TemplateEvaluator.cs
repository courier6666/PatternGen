using System.Text;
using PatternGen.Core.Generation.Ast;

namespace PatternGen.Core.Generation.Evaluator;

public sealed class TemplateEvaluator
{
    private readonly INestedTemplateResolver _nested;

    public TemplateEvaluator(INestedTemplateResolver? nestedResolver = null)
    {
        _nested = nestedResolver ?? DictionaryNestedTemplateResolver.Empty;
    }

    public string Evaluate(TemplateTree tree, TemplateContext context)
    {
        var buffer = new StringBuilder();
        Emit(tree.Nodes, context, buffer);
        return buffer.ToString();
    }

    private void Emit(IReadOnlyList<TemplateNode> nodes, TemplateContext ctx, StringBuilder buffer)
    {
        foreach (var node in nodes)
        {
            switch (node)
            {
                case TextNode text:
                    buffer.Append(text.Text);
                    break;

                case PlaceholderNode placeholder:
                    buffer.Append(TemplateHelpers.Apply(placeholder.Helper, ctx.Resolve(placeholder.Path)));
                    break;

                case IfBlock ifBlock:
                    if (ctx.IsTruthy(ifBlock.Path) != ifBlock.Negate)
                        Emit(ifBlock.Body, ctx, buffer);
                    break;

                case LoopBlock loopBlock:
                {
                    var items = ctx.ResolveEnumerable(loopBlock.Path).ToList();
                    for (int i = 0; i < items.Count; i++)
                    {
                        ctx.PushLoopFrame(items[i], i, items.Count);
                        try { Emit(loopBlock.Body, ctx, buffer); }
                        finally { ctx.PopLoopFrame(); }
                    }
                    break;
                }

                case NestedTemplate nested:
                    if (!_nested.TryResolve(nested.Name, out var subtree))
                        throw new InvalidOperationException(
                            $"Nested template '{nested.Name}' is not registered with the resolver.");
                    Emit(subtree.Nodes, ctx, buffer);
                    break;

                default:
                    throw new InvalidOperationException($"Unknown template node type: {node.GetType().Name}");
            }
        }
    }
}
