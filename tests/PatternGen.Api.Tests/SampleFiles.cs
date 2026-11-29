using System.Text;
using System.Text.Json.Nodes;

namespace PatternGen.Api.Tests;

/// <summary>Access to samples/&lt;Pattern&gt;/*.request.json and the sample app under examples/.</summary>
internal static class SampleFiles
{
    public static string SamplesDir { get; } = Path.Combine(PatternGenApiFactory.RepoRoot, "samples");

    public static string SampleAppDir { get; } = Path.Combine(PatternGenApiFactory.RepoRoot, "examples", "PatternGen.SampleApp");

    public static string GeneratedDir { get; } = Path.Combine(SampleAppDir, "Generated");

    /// <summary>Sample names like "Observer/01-stock-ticker", from the per-pattern sample folders.</summary>
    public static IReadOnlyList<string> PatternSamples()
        => Directory.EnumerateDirectories(SamplesDir)
            .SelectMany(d => Directory.EnumerateFiles(d, "*.request.json"))
            .Select(p => Path.GetRelativePath(SamplesDir, p).Replace('\\', '/').Replace(".request.json", string.Empty))
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToList();

    public static string ReadSample(string name) => File.ReadAllText(Path.Combine(SamplesDir, name + ".request.json"));

    /// <summary>Checked-in regenerated files, keyed "Pattern/RelativePath".</summary>
    public static IReadOnlyDictionary<string, string> CheckedInGenerated()
        => Directory.EnumerateFiles(GeneratedDir, "*.cs", SearchOption.AllDirectories)
            .ToDictionary(
                p => Path.GetRelativePath(GeneratedDir, p).Replace('\\', '/'),
                File.ReadAllText,
                StringComparer.Ordinal);

    /// <summary>All sample models merged into one: every entity and every pattern.</summary>
    public static JsonObject MergedModel()
    {
        var entities = new JsonArray();
        var patterns = new JsonArray();
        foreach (var sample in PatternSamples())
        {
            var model = JsonNode.Parse(ReadSample(sample))!["model"]!;
            foreach (var e in model["entities"]!.AsArray()) entities.Add(e!.DeepClone());
            foreach (var p in model["patterns"]!.AsArray()) patterns.Add(p!.DeepClone());
        }
        return new JsonObject { ["entities"] = entities, ["patterns"] = patterns };
    }

    /// <summary>
    /// The sample app as a project context, the way the VSIX collects it (compiler settings from the csproj).
    /// By default every source file is included, Generated/ too, as after an earlier generation.
    /// </summary>
    public static JsonObject SampleAppContext(Func<string, bool>? include = null)
    {
        var sources = new JsonArray();
        foreach (var path in Directory.EnumerateFiles(SampleAppDir, "*.cs", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
        {
            var rel = Path.GetRelativePath(SampleAppDir, path).Replace('\\', '/');
            if (rel.StartsWith("bin/", StringComparison.Ordinal) || rel.StartsWith("obj/", StringComparison.Ordinal))
                continue;
            if (include is not null && !include(rel))
                continue;
            sources.Add(new JsonObject { ["path"] = rel, ["content"] = File.ReadAllText(path) });
        }

        return new JsonObject
        {
            ["projectName"] = "PatternGen.SampleApp",
            ["rootNamespace"] = "PatternGen.SampleApp",
            ["targetFramework"] = "net8.0",
            ["outputType"] = "Exe",
            ["nullable"] = "enable",
            ["implicitUsings"] = false,
            ["sourceFiles"] = sources
        };
    }

    public static bool HandWritten(string relativePath) => !relativePath.StartsWith("Generated/", StringComparison.Ordinal);

    public static StringContent JsonContent(string json) => new(json, Encoding.UTF8, "application/json");

    public static string Normalize(string s) => s.Replace("\r\n", "\n");
}
