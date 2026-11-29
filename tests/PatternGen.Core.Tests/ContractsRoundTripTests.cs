using System.Text.Json;
using PatternGen.Contracts;

namespace PatternGen.Core.Tests;

public class ContractsRoundTripTests
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    private static T RoundTrip<T>(T value)
    {
        var json = JsonSerializer.Serialize(value, Options);
        return JsonSerializer.Deserialize<T>(json, Options)!;
    }

    [Fact]
    public void DiagnosticDto_round_trips()
    {
        var dto = new DiagnosticDto
        {
            Severity = DiagnosticSeverity.Error,
            Id = "PG0002",
            Message = "Role 'subject' must reference an existing entity.",
            File = "Observers/IObserver.cs",
            Line = 12,
            Column = 5
        };

        var copy = RoundTrip(dto);

        Assert.Equal(dto, copy);
    }

    [Fact]
    public void GeneratedFile_round_trips()
    {
        var dto = new GeneratedFile { RelativePath = "Observers/IObserver.cs", Content = "namespace X;" };

        var copy = RoundTrip(dto);

        Assert.Equal(dto, copy);
    }

    [Fact]
    public void SourceFileDto_round_trips()
    {
        var dto = new SourceFileDto { Path = "Models/Order.cs", Content = "public class Order {}" };

        var copy = RoundTrip(dto);

        Assert.Equal(dto, copy);
    }

    [Fact]
    public void ProjectContext_round_trips_with_collections()
    {
        var dto = new ProjectContext
        {
            ProjectName = "MyApp",
            RootNamespace = "MyApp",
            TargetFramework = "net8.0",
            SourceFiles = new[] { new SourceFileDto { Path = "A.cs", Content = "// a" } },
            References = new[] { "System.Runtime.dll" },
            ProjectReferences = new[] { "MyApp.Domain" }
        };

        var copy = RoundTrip(dto);

        Assert.Equal(dto.ProjectName, copy.ProjectName);
        Assert.Equal(dto.RootNamespace, copy.RootNamespace);
        Assert.Equal(dto.TargetFramework, copy.TargetFramework);
        Assert.Equal(dto.SourceFiles.Count, copy.SourceFiles.Count);
        Assert.Equal(dto.SourceFiles[0].Path, copy.SourceFiles[0].Path);
        Assert.Equal(dto.References, copy.References);
        Assert.Equal(dto.ProjectReferences, copy.ProjectReferences);
    }

    [Fact]
    public void GenerateRequest_round_trips_with_opaque_model()
    {
        var dto = new GenerateRequest
        {
            Model = JsonSerializer.Deserialize<JsonElement>("""{"entities":[],"patterns":[]}"""),
            ProjectContext = new ProjectContext { ProjectName = "App", RootNamespace = "App" }
        };

        var copy = RoundTrip(dto);

        Assert.Equal("App", copy.ProjectContext.ProjectName);
        Assert.NotNull(copy.Model);
        var model = Assert.IsType<JsonElement>(copy.Model);
        Assert.Equal(JsonValueKind.Object, model.ValueKind);
        Assert.True(model.TryGetProperty("entities", out _));
    }

    [Fact]
    public void GenerateResponse_success_shape()
    {
        var dto = new GenerateResponse
        {
            Success = true,
            Files = new[] { new GeneratedFile { RelativePath = "A.cs", Content = "// a" } },
            Diagnostics = new[]
            {
                new DiagnosticDto { Severity = DiagnosticSeverity.Warning, Id = "CS0168", Message = "unused" }
            }
        };

        var copy = RoundTrip(dto);

        Assert.True(copy.Success);
        Assert.Single(copy.Files);
        Assert.Single(copy.Diagnostics);
        Assert.Equal(DiagnosticSeverity.Warning, copy.Diagnostics[0].Severity);
    }

    [Fact]
    public void GenerateResponse_failure_shape_has_no_files()
    {
        var dto = new GenerateResponse
        {
            Success = false,
            Diagnostics = new[]
            {
                new DiagnosticDto { Severity = DiagnosticSeverity.Error, Id = "PG0002", Message = "bad role" }
            }
        };

        var copy = RoundTrip(dto);

        Assert.False(copy.Success);
        Assert.Empty(copy.Files);
        Assert.Equal("PG0002", copy.Diagnostics[0].Id);
    }

    [Fact]
    public void ValidateRequest_and_Response_round_trip()
    {
        var req = new ValidateRequest { Model = JsonSerializer.Deserialize<JsonElement>("""{"ok":true}""") };
        var reqCopy = RoundTrip(req);
        Assert.NotNull(reqCopy.Model);

        var resp = new ValidateResponse
        {
            Success = true,
            Diagnostics = System.Array.Empty<DiagnosticDto>()
        };
        var respCopy = RoundTrip(resp);
        Assert.True(respCopy.Success);
        Assert.Empty(respCopy.Diagnostics);
    }

    [Fact]
    public void ProjectContext_round_trips_compilation_settings()
    {
        var dto = new ProjectContext
        {
            OutputType = "Exe",
            Nullable = "enable",
            LangVersion = "12",
            ImplicitUsings = true,
            GlobalUsings = new[] { "MyApp.Shared" },
            PreprocessorSymbols = new[] { "DEBUG", "TRACE" },
            FrameworkReferences = new[] { "Microsoft.AspNetCore.App" }
        };

        var copy = RoundTrip(dto);

        Assert.Equal("Exe", copy.OutputType);
        Assert.Equal("enable", copy.Nullable);
        Assert.Equal("12", copy.LangVersion);
        Assert.True(copy.ImplicitUsings);
        Assert.Equal(dto.GlobalUsings, copy.GlobalUsings);
        Assert.Equal(dto.PreprocessorSymbols, copy.PreprocessorSymbols);
        Assert.Equal(dto.FrameworkReferences, copy.FrameworkReferences);
    }

    [Fact]
    public void ProjectContext_defaults_keep_old_requests_valid()
    {
        var copy = JsonSerializer.Deserialize<ProjectContext>("""{"projectName":"App"}""", Options)!;

        Assert.Equal("Library", copy.OutputType);
        Assert.Null(copy.Nullable);
        Assert.False(copy.ImplicitUsings);
        Assert.Empty(copy.GlobalUsings);
    }

    [Fact]
    public void GeneratedFile_round_trips_pattern_and_scaffold_flag()
    {
        var dto = new GeneratedFile { RelativePath = "PriceAlert.cs", Content = "// a", Pattern = "Observer", Scaffold = true };

        Assert.Equal(dto, RoundTrip(dto));
    }

    [Fact]
    public void DiagnosticDto_round_trips_origin()
    {
        var dto = new DiagnosticDto { Severity = DiagnosticSeverity.Error, Id = "CS0246", Message = "x", Origin = DiagnosticOrigin.Project };

        Assert.Equal(dto, RoundTrip(dto));
    }

    [Fact]
    public void ValidateRequest_round_trips_optional_project_context()
    {
        var req = new ValidateRequest { ProjectContext = new ProjectContext { ProjectName = "App" } };

        Assert.Equal("App", RoundTrip(req).ProjectContext!.ProjectName);
        Assert.Null(RoundTrip(new ValidateRequest()).ProjectContext);
    }

    [Fact]
    public void Request_uses_camelCase_json()
    {
        var dto = new GenerateRequest
        {
            ProjectContext = new ProjectContext { ProjectName = "App", RootNamespace = "App.Ns" }
        };

        var json = JsonSerializer.Serialize(dto, Options);

        Assert.Contains("\"projectContext\"", json);
        Assert.Contains("\"projectName\":\"App\"", json);
        Assert.Contains("\"rootNamespace\":\"App.Ns\"", json);
    }
}
