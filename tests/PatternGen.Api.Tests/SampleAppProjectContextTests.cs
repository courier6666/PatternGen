using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using PatternGen.Contracts;

namespace PatternGen.Api.Tests;

/// <summary>
/// Uses the real sample app (examples/PatternGen.SampleApp) as the project context: every sample model in one
/// request, verified by Roslyn against the hand-written code that depends on the generated types.
/// This is the request regenerate.ps1 sends.
/// </summary>
public class SampleAppProjectContextTests : IClassFixture<PatternGenApiFactory>
{
    private readonly PatternGenApiFactory _factory;

    public SampleAppProjectContextTests(PatternGenApiFactory factory) => _factory = factory;

    private async Task<(HttpStatusCode Status, GenerateResponse Body)> Generate(JsonObject model, JsonObject context)
    {
        var request = new JsonObject { ["model"] = model, ["projectContext"] = context };
        var response = await _factory.CreateClient().PostAsync("/api/generate", SampleFiles.JsonContent(request.ToJsonString()));
        var body = await response.Content.ReadFromJsonAsync<GenerateResponse>();
        Assert.NotNull(body);
        return (response.StatusCode, body!);
    }

    [Fact]
    public async Task All_samples_verify_against_the_sample_app_and_reproduce_its_generated_folder()
    {
        var (status, body) = await Generate(SampleFiles.MergedModel(), SampleFiles.SampleAppContext());

        Assert.True(status == HttpStatusCode.OK,
            string.Join("; ", body.Diagnostics.Select(d => $"{d.Id} {d.File}:{d.Line} {d.Message}")));
        Assert.DoesNotContain(body.Diagnostics, d => d.Severity >= DiagnosticSeverity.Warning);

        var expected = SampleFiles.CheckedInGenerated();
        var actual = body.Files.Where(f => !f.Scaffold).ToDictionary(f => $"{f.Pattern}/{f.RelativePath}", f => f.Content);
        Assert.Equal(expected.Keys.OrderBy(k => k, StringComparer.Ordinal), actual.Keys.OrderBy(k => k, StringComparer.Ordinal));
        foreach (var (key, content) in expected)
            Assert.True(SampleFiles.Normalize(content) == SampleFiles.Normalize(actual[key]),
                $"{key} differs from the generator output. Run examples/PatternGen.SampleApp/regenerate.ps1.");
    }

    [Fact]
    public async Task Scaffolds_the_app_already_implements_are_skipped()
    {
        var (_, body) = await Generate(SampleFiles.MergedModel(), SampleFiles.SampleAppContext());

        Assert.DoesNotContain(body.Files, f => f.Scaffold);
        Assert.Contains(body.Diagnostics, d => d.Id == "PG0017" && d.File == "PriceDisplay.cs" && d.Severity == DiagnosticSeverity.Info);
        Assert.Contains(body.Diagnostics, d => d.Id == "PG0017" && d.File == "Customer.Behavior.cs");
    }

    [Fact]
    public async Task Missing_pattern_leaves_hand_written_code_unresolved_and_returns_CS0246()
    {
        // Before the first generation (hand-written sources only), without the stock-ticker Observer pattern:
        // PriceDisplay and PriceAlert implement IStockObserver, which is now never generated.
        var model = SampleFiles.MergedModel();
        var patterns = model["patterns"]!.AsArray();
        patterns.Remove(patterns.Single(p => (string?)p!["target"] == "StockTicker"));

        var (status, body) = await Generate(model, SampleFiles.SampleAppContext(SampleFiles.HandWritten));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        Assert.Empty(body.Files);
        Assert.Contains(body.Diagnostics, d => d.Id == "CS0246" && d.File == "Observer/PriceDisplay.cs" && d.Origin == DiagnosticOrigin.Project);
    }

    [Fact]
    public async Task Single_sample_verifies_against_only_the_sources_it_needs()
    {
        // The Builder pizza sample against the app's real Pizza and PizzaBuilder sources: the namespace of the
        // generated half comes from where the project declares Pizza.
        var model = (JsonObject)JsonNode.Parse(SampleFiles.ReadSample("Builder/01-pizza"))!["model"]!.DeepClone();

        var context = SampleFiles.SampleAppContext(rel => rel is "Builder/Pizza.cs" or "Builder/PizzaBuilder.cs");
        context["outputType"] = "Library"; // a slice of the app has no Main

        var (status, body) = await Generate(model, context);

        Assert.Equal(HttpStatusCode.OK, status);
        var file = Assert.Single(body.Files);
        Assert.Equal("PizzaBuilder.cs", file.RelativePath);
        Assert.Contains("namespace PatternGen.SampleApp;", file.Content);
    }
}
