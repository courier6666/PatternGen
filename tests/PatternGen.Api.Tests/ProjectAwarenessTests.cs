using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using PatternGen.Contracts;

namespace PatternGen.Api.Tests;

/// <summary>
/// Generation that takes the existing project into account: namespaces, conflicts, scaffolds, earlier output,
/// project-aware constraints, plus the schema endpoint.
/// </summary>
public class ProjectAwarenessTests : IClassFixture<PatternGenApiFactory>
{
    private readonly PatternGenApiFactory _factory;

    public ProjectAwarenessTests(PatternGenApiFactory factory) => _factory = factory;

    private static JsonObject Observer(string subject, string observer, bool typedUpdate = false, string[]? concrete = null) => new()
    {
        ["pattern"] = "Observer",
        ["target"] = subject,
        ["roles"] = new JsonObject
        {
            ["subject"] = subject,
            ["observer"] = observer,
            ["concreteObservers"] = new JsonArray((concrete ?? Array.Empty<string>()).Select(c => (JsonNode?)c).ToArray())
        },
        ["options"] = new JsonObject { ["typedUpdate"] = typedUpdate }
    };

    private static JsonObject Model(IEnumerable<(string Name, string Type)> entities, params JsonObject[] patterns) => new()
    {
        ["entities"] = new JsonArray(entities.Select(e => (JsonNode?)new JsonObject { ["name"] = e.Name, ["type"] = e.Type }).ToArray()),
        ["patterns"] = new JsonArray(patterns.Select(p => (JsonNode?)p.DeepClone()).ToArray())
    };

    private static JsonObject Context(params (string Path, string Content)[] sources) => new()
    {
        ["projectName"] = "App",
        ["rootNamespace"] = "App",
        ["sourceFiles"] = new JsonArray(sources.Select(s => (JsonNode?)new JsonObject { ["path"] = s.Path, ["content"] = s.Content }).ToArray())
    };

    private async Task<(HttpStatusCode Status, GenerateResponse Body)> Generate(JsonObject model, JsonObject context, string route = "/api/generate")
    {
        var request = new JsonObject { ["model"] = model.DeepClone(), ["projectContext"] = context.DeepClone() };
        var response = await _factory.CreateClient().PostAsync(route, SampleFiles.JsonContent(request.ToJsonString()));
        var body = await response.Content.ReadFromJsonAsync<GenerateResponse>();
        return (response.StatusCode, body!);
    }

    [Fact]
    public async Task Namespace_follows_the_existing_target_type()
    {
        var (status, body) = await Generate(
            Model(new[] { ("Order", "class"), ("IOrderObserver", "interface") }, Observer("Order", "IOrderObserver")),
            Context(("Models/Order.cs", "namespace App.Sales; public partial class Order { }")));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.All(body.Files, f => Assert.Contains("namespace App.Sales;", f.Content));
    }

    [Fact]
    public async Task Namespace_defaults_to_the_root_namespace_and_can_be_overridden()
    {
        var pattern = Observer("Order", "IOrderObserver");
        var (_, inferred) = await Generate(Model(new[] { ("Order", "class"), ("IOrderObserver", "interface") }, pattern), Context());

        pattern["namespace"] = "App.Events";
        var (_, explicitNs) = await Generate(Model(new[] { ("Order", "class"), ("IOrderObserver", "interface") }, pattern), Context());

        Assert.All(inferred.Files, f => Assert.Contains("namespace App;", f.Content));
        Assert.All(explicitNs.Files, f => Assert.Contains("namespace App.Events;", f.Content));
    }

    [Fact]
    public async Task Existing_interface_with_the_generated_name_is_PG0016()
    {
        var (status, body) = await Generate(
            Model(new[] { ("Order", "class"), ("IOrderObserver", "interface") }, Observer("Order", "IOrderObserver")),
            Context(("IOrderObserver.cs", "namespace App; public interface IOrderObserver { }")));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        Assert.Contains(body.Diagnostics, d => d.Id == "PG0016" && d.Origin == DiagnosticOrigin.Generated);
        Assert.DoesNotContain(body.Diagnostics, d => d.Id == "CS0101");
    }

    [Fact]
    public async Task Two_subjects_sharing_an_observer_interface_merge_identical_output()
    {
        var entities = new[] { ("Order", "class"), ("Customer", "class"), ("IObserver", "interface") };

        var (status, body) = await Generate(
            Model(entities, Observer("Order", "IObserver"), Observer("Customer", "IObserver")),
            Context());

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Single(body.Files, f => f.RelativePath == "IObserver.cs");
    }

    [Fact]
    public async Task Shared_observer_interface_with_different_content_is_PG0015()
    {
        var entities = new[] { ("Order", "class"), ("Customer", "class"), ("IObserver", "interface") };

        var (status, body) = await Generate(
            Model(entities, Observer("Order", "IObserver", typedUpdate: true), Observer("Customer", "IObserver", typedUpdate: true)),
            Context());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        Assert.Contains(body.Diagnostics, d => d.Id == "PG0015" && d.File == "IObserver.cs");
    }

    [Fact]
    public async Task Regenerating_over_earlier_output_does_not_conflict()
    {
        var model = Model(new[] { ("Order", "class"), ("IOrderObserver", "interface") }, Observer("Order", "IOrderObserver"));
        var (_, first) = await Generate(model, Context());

        // The project now contains the earlier output, as the VSIX would send it.
        var context = Context(first.Files.Select(f => ($"Generated/{f.RelativePath}", f.Content)).ToArray());
        var (status, second) = await Generate(model, context);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(first.Files.Select(f => f.Content), second.Files.Select(f => f.Content));
    }

    [Fact]
    public async Task Scaffolds_are_returned_only_for_types_the_project_does_not_have()
    {
        var (status, body) = await Generate(
            Model(new[] { ("Order", "class"), ("IOrderObserver", "interface") }, Observer("Order", "IOrderObserver", concrete: new[] { "Mailer", "Logger" })),
            Context(("Logger.cs", "namespace App; public sealed class Logger : IOrderObserver { public void Update(object s) { } }")));

        Assert.Equal(HttpStatusCode.OK, status);
        var scaffold = Assert.Single(body.Files, f => f.Scaffold);
        Assert.Equal("Mailer.cs", scaffold.RelativePath);
        Assert.Contains(body.Diagnostics, d => d.Id == "PG0017" && d.File == "Logger.cs");
    }

    [Fact]
    public async Task SubjectMustExist_uses_the_project_on_generate_and_validate()
    {
        var pattern = Observer("Order", "IOrderObserver");
        pattern["constraints"] = new JsonObject { ["subjectMustExist"] = true };
        var model = Model(new[] { ("Order", "class"), ("IOrderObserver", "interface") }, pattern);

        var (missingStatus, missing) = await Generate(model, Context());
        var (presentStatus, _) = await Generate(model, Context(("Order.cs", "namespace App; public partial class Order { }")));
        var (validateStatus, validate) = await Generate(model, Context(), "/api/validate");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, missingStatus);
        Assert.Contains(missing.Diagnostics, d => d.Id == "PG0020");
        Assert.Equal(HttpStatusCode.OK, presentStatus);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, validateStatus);
        Assert.Contains(validate.Diagnostics, d => d.Id == "PG0020");
    }

    [Fact]
    public async Task Validate_without_project_context_skips_project_checks()
    {
        var pattern = Observer("Order", "IOrderObserver");
        pattern["constraints"] = new JsonObject { ["subjectMustExist"] = true };
        var request = new JsonObject { ["model"] = Model(new[] { ("Order", "class"), ("IOrderObserver", "interface") }, pattern) };

        var response = await _factory.CreateClient().PostAsync("/api/validate", SampleFiles.JsonContent(request.ToJsonString()));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_option_is_reported_before_compiling()
    {
        var pattern = Observer("Order", "IOrderObserver");
        pattern["options"] = new JsonObject { ["notifyMethod"] = "notify me" };

        var (status, body) = await Generate(Model(new[] { ("Order", "class"), ("IOrderObserver", "interface") }, pattern), Context());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        Assert.Contains(body.Diagnostics, d => d.Id == "PG0013" && d.Origin == DiagnosticOrigin.Model);
        Assert.DoesNotContain(body.Diagnostics, d => d.Id.StartsWith("CS", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Schema_endpoint_returns_the_model_schema()
    {
        var response = await _factory.CreateClient().GetAsync("/api/schema");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/schema+json", response.Content.Headers.ContentType?.MediaType);
        var schema = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.Equal("http://json-schema.org/draft-07/schema#", (string)schema["$schema"]!);
        Assert.NotNull(schema["definitions"]!["pattern.Strategy"]);
    }

    [Fact]
    public async Task Checked_in_schema_matches_the_endpoint()
    {
        var path = Path.Combine(PatternGenApiFactory.RepoRoot, "schemas", "model.schema.json");
        var served = JsonNode.Parse(await _factory.CreateClient().GetStringAsync("/api/schema"))!;

        Assert.True(File.Exists(path), "schemas/model.schema.json is missing; save the /api/schema output there.");
        Assert.True(JsonNode.DeepEquals(served, JsonNode.Parse(File.ReadAllText(path))),
            "schemas/model.schema.json is out of date; save the /api/schema output there.");
    }
}
