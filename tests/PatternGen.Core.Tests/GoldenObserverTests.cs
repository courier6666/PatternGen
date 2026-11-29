using System.IO;
using PatternGen.Core.Catalog;
using PatternGen.Core.Generation.Context;
using PatternGen.Core.Generation.Evaluator;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Patterns.Observer;

namespace PatternGen.Core.Tests;

public class GoldenObserverTests
{
    private static (string path, string content) Render(PatternTemplate template, TemplateContext ctx)
    {
        var evaluator = new TemplateEvaluator();
        var path = evaluator.Evaluate(template.OutputPath, ctx);
        var content = evaluator.Evaluate(template.Body, ctx);
        return (path, content);
    }

    [Fact]
    public void Observer_sample_matches_golden_files()
    {
        var catalog = new FileSystemTemplateCatalog(TemplatesRoot.Path("templates"));
        Assert.True(catalog.TryGet("Observer", out var manifest));

        var model = new ModelJsonParser().Parse(SampleModels.LoadOrderObserver()).Model!;
        var observerParse = new ObserverPatternParser().Parse(model.Patterns[0]);
        Assert.True(observerParse.Success);
        var ctx = new TemplateContextFactory().Build(observerParse.Model!, model);

        var outputs = manifest.Templates.Select(t => Render(t, ctx)).ToDictionary(p => p.path, p => p.content);

        Assert.Contains("Order.Observable.cs", outputs.Keys);
        Assert.Contains("IObserver.cs", outputs.Keys);

        AssertMatchesGolden("Order.Observable.cs", outputs["Order.Observable.cs"]);
        AssertMatchesGolden("IObserver.cs", outputs["IObserver.cs"]);
    }

    private static void AssertMatchesGolden(string name, string actual)
    {
        var goldenPath = TemplatesRoot.Path("tests", "PatternGen.Core.Tests", "Golden", "Observer", name);
        Assert.True(File.Exists(goldenPath), $"Golden file missing: {goldenPath}");

        var expected = File.ReadAllText(goldenPath);
        Assert.Equal(Normalize(expected), Normalize(actual));
    }

    private static string Normalize(string s) => s.Replace("\r\n", "\n");
}
