using PatternGen.Contracts;
using PatternGen.Core.Catalog;
using PatternGen.Core.Generation.Evaluator;

namespace PatternGen.Core.Generation.Output;

/// <summary>
/// Files = { G(p, Ctx) | p ∈ Templates }. A plain template is one top-level call (one file); a template with
/// <c>foreach</c> is one top-level call per collection element, with <c>{{this}}</c> bound to it; a template
/// with <c>when</c> is skipped when the value is falsy.
/// </summary>
public sealed class PatternFileGenerator
{
    private readonly TemplateEvaluator _evaluator;

    public PatternFileGenerator(TemplateEvaluator? evaluator = null)
    {
        _evaluator = evaluator ?? new TemplateEvaluator();
    }

    public IReadOnlyList<GeneratedFile> Generate(PatternManifest manifest, TemplateContext context)
    {
        var files = new List<GeneratedFile>();

        foreach (var template in manifest.Templates)
        {
            if (template.When is not null && !context.IsTruthy(template.When))
                continue;

            if (template.Foreach is null)
            {
                files.Add(Render(manifest, template, context));
                continue;
            }

            var items = context.ResolveEnumerable(template.Foreach).ToList();
            for (int i = 0; i < items.Count; i++)
            {
                context.PushLoopFrame(items[i], i, items.Count);
                try { files.Add(Render(manifest, template, context)); }
                finally { context.PopLoopFrame(); }
            }
        }

        return files;
    }

    private GeneratedFile Render(PatternManifest manifest, PatternTemplate template, TemplateContext context) => new()
    {
        RelativePath = _evaluator.Evaluate(template.OutputPath, context),
        Content = _evaluator.Evaluate(template.Body, context),
        Pattern = manifest.PatternType,
        Scaffold = template.Scaffold
    };
}
