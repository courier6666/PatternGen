using System.Globalization;
using System.Text.Json;
using PatternGen.Contracts;
using PatternGen.Core.Catalog;
using PatternGen.Core.Generation.Context;
using PatternGen.Core.Generation.Output;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;
using PatternGen.Core.Pipeline;
using PatternGen.Core.Verification;

namespace PatternGen.Bench;

/// <summary>Shared setup: repository paths, the catalog, pipelines in different modes, samples.</summary>
internal sealed class Bench
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Bench(int runs)
    {
        Runs = runs;
        RepoRoot = FindRepoRoot();
        Catalog = new FileSystemTemplateCatalog(Path.Combine(RepoRoot, "templates"));
    }

    public int Runs { get; }

    public string RepoRoot { get; }

    public string SamplesDir => Path.Combine(RepoRoot, "samples");

    public string SampleAppDir => Path.Combine(RepoRoot, "examples", "PatternGen.SampleApp");

    public FileSystemTemplateCatalog Catalog { get; }

    public GenerationPipeline Pipeline(PipelineOptions? options = null, IStaticVerifier? verifier = null) => new(
        Catalog,
        new ModelJsonParser(),
        new EntityValidator(),
        PatternComponents.Parsers(),
        PatternComponents.Validators(),
        new SpecificationRunner(StandardPredicates.CreateRegistry()),
        new TemplateContextFactory(),
        verifier ?? new RoslynStaticVerifier(),
        options: options);

    /// <summary>
    /// Templates that are not design patterns. Entity generates the model's own classes (properties, signatures),
    /// so the per-pattern measurements leave it out.
    /// </summary>
    public static readonly IReadOnlySet<string> NonPatterns = new HashSet<string>(StringComparer.Ordinal) { "Entity" };

    public static bool IsPattern(string templateName) => !NonPatterns.Contains(templateName);

    /// <summary>(name, model, projectContext) for every samples/&lt;Pattern&gt;/*.request.json; non-pattern templates only when asked.</summary>
    public IEnumerable<(string Name, JsonElement Model, ProjectContext Context)> Samples(bool includeNonPatterns = false)
    {
        foreach (var file in Directory.EnumerateDirectories(SamplesDir).Where(d => includeNonPatterns || IsPattern(Path.GetFileName(d))).OrderBy(d => d, StringComparer.Ordinal)
                     .SelectMany(d => Directory.EnumerateFiles(d, "*.request.json").OrderBy(f => f, StringComparer.Ordinal)))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            yield return (
                Path.GetRelativePath(SamplesDir, file).Replace('\\', '/').Replace(".request.json", string.Empty),
                doc.RootElement.GetProperty("model").Clone(),
                doc.RootElement.GetProperty("projectContext").Deserialize<ProjectContext>(Json)!);
        }
    }

    public JsonElement MergedModel(bool includeNonPatterns = false)
    {
        var entities = new List<JsonElement>();
        var patterns = new List<JsonElement>();
        foreach (var (_, model, _) in Samples(includeNonPatterns))
        {
            entities.AddRange(model.GetProperty("entities").EnumerateArray());
            patterns.AddRange(model.GetProperty("patterns").EnumerateArray());
        }
        return JsonSerializer.SerializeToElement(new { entities, patterns });
    }

    /// <summary>The sample app as the VSIX would send it.</summary>
    public ProjectContext SampleAppContext() => new()
    {
        ProjectName = "PatternGen.SampleApp",
        RootNamespace = "PatternGen.SampleApp",
        TargetFramework = "net8.0",
        OutputType = "Exe",
        Nullable = "enable",
        SourceFiles = Directory.EnumerateFiles(SampleAppDir, "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                        && !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .OrderBy(p => p, StringComparer.Ordinal)
            .Select(p => new SourceFileDto { Path = Path.GetRelativePath(SampleAppDir, p).Replace('\\', '/'), Content = File.ReadAllText(p) })
            .ToList()
    };

    public static int MeaningfulLines(string text)
    {
        var body = WithoutHeader(text);
        return body.Split('\n').Select(l => l.Trim()).Count(l => l.Trim('{', '}', '[', ']', ',', ';', ' ').Length > 0);
    }

    public static string WithoutHeader(string text)
        => GeneratedFileHeader.IsPresent(text)
            ? text.Substring(text.IndexOf("</auto-generated>", StringComparison.Ordinal) + "</auto-generated>".Length)
            : text;

    public static double Median(IEnumerable<double> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        return sorted.Count == 0 ? 0 : sorted[sorted.Count / 2];
    }

    public static string Invariant(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PatternGen.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Run from inside the PatternGen repository.");
    }
}
