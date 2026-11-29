using System.Text.Json;
using PatternGen.Contracts;
using PatternGen.Core.Catalog;
using PatternGen.Core.Generation.Context;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;
using PatternGen.Core.Pipeline;
using PatternGen.Core.Verification;

namespace PatternGen.Core.Tests;

/// <summary>Stages can be switched off for measurement (ablation); the default runs all of them.</summary>
public class PipelineOptionsTests
{
    private const string BadName = """
        {
          "entities": [ { "name": "Order", "type": "class" }, { "name": "IOrderObserver", "type": "interface" } ],
          "patterns": [ { "pattern": "Observer", "target": "Order",
                          "roles": { "subject": "Order", "observer": "IOrderObserver" },
                          "options": { "notifyMethod": "notify me" } } ]
        }
        """;

    private static GenerationPipeline Pipeline(PipelineOptions? options) => new(
        new FileSystemTemplateCatalog(TemplatesRoot.Path("templates")),
        new ModelJsonParser(),
        new EntityValidator(),
        PatternComponents.Parsers(),
        PatternComponents.Validators(),
        new SpecificationRunner(StandardPredicates.CreateRegistry()),
        new TemplateContextFactory(),
        new RoslynStaticVerifier(),
        options: options);

    private static JsonElement Model => JsonDocument.Parse(BadName).RootElement.Clone();

    [Fact]
    public async Task Default_runs_every_stage()
    {
        var result = await Pipeline(null).GenerateAsync(Model, new ProjectContext());

        Assert.False(result.Success);
        Assert.Contains(result.Diagnostics, d => d.Id == "PG0013");
    }

    [Fact]
    public async Task Without_validators_the_compiler_catches_it()
    {
        var result = await Pipeline(PipelineOptions.Full with { PatternValidators = false }).GenerateAsync(Model, new ProjectContext());

        Assert.False(result.Success);
        Assert.DoesNotContain(result.Diagnostics, d => d.Id == "PG0013");
        Assert.Contains(result.Diagnostics, d => d.Id.StartsWith("CS", StringComparison.Ordinal));
    }

    [Fact]
    public async Task With_every_check_off_the_broken_code_is_returned()
    {
        var options = new PipelineOptions { PatternValidators = false, Specification = false, ConstraintChecks = false, Reconcile = false, Verify = false };

        var result = await Pipeline(options).GenerateAsync(Model, new ProjectContext());

        Assert.True(result.Success);
        Assert.Contains(result.Files, f => f.Content.Contains("public void notify me()"));
    }
}
