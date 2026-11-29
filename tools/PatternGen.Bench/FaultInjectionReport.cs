using System.Text;
using PatternGen.Contracts;
using PatternGen.Core.Generation.Output;
using PatternGen.Core.Pipeline;
using PatternGen.Core.Verification;
using static PatternGen.Bench.Bench;

namespace PatternGen.Bench;

/// <summary>
/// Baselines B and C: the same seeded mistakes through PatternGen with stages switched off.
/// <list type="bullet">
/// <item>Caught before writing: the pipeline rejects the model (stage: model checks, reconciler or Roslyn).</item>
/// <item>Fails at build: files are written, then the project's real build fails (found later, far from the cause).</item>
/// <item>Slipped through: files are written and the project builds, but the code is wrong, or hand-written code was overwritten.</item>
/// </list>
/// Valid controls are correct models: rejecting one is a false alarm.
/// </summary>
internal static class FaultInjectionReport
{
    private sealed record Mode(string Name, string Description, PipelineOptions Options, bool LegacyVerifier = false);

    private static readonly PipelineOptions NoChecks = new()
    {
        PatternValidators = false, Specification = false, ConstraintChecks = false, Reconcile = false, Verify = false
    };

    private static readonly Mode[] Modes =
    {
        new("B: template engine", "generate only: JSON parsing and key types, no validation, no compiler (like T4/Scriban)", NoChecks),
        new("PatternGen before", "specification predicates + the previous verifier (backend runtime references, project settings ignored); no validators, constraint checks or reconciler",
            NoChecks with { Specification = true, Verify = true }, LegacyVerifier: true),
        new("C1: + model checks", "+ pattern validators, specification and constraint checks", NoChecks with { PatternValidators = true, Specification = true, ConstraintChecks = true }),
        new("C2: + reconciler", "+ output reconciliation (conflicts, scaffolds, earlier output)", PipelineOptions.Full with { Verify = false }),
        new("Full", "+ project-aware Roslyn verification (target framework, settings, usings)", PipelineOptions.Full),
    };

    private enum Outcome { Model, Reconciler, Compiler, Build, Slipped, UserCodeLost, Accepted, FalseAlarm }

    /// <summary>Seeded mistakes for one pattern, as the effort report needs them.</summary>
    public sealed record PatternFaults(int Mistakes, int CaughtBeforeWriting, int Silent, int SilentPrevented);

    /// <summary>Per pattern: how many seeded mistakes the full pipeline catches, and how many of them a template engine lets through silently.</summary>
    public static async Task<IReadOnlyDictionary<string, PatternFaults>> PerPatternAsync(Bench bench)
    {
        var outcomes = await EvaluateAsync(bench, new[] { Modes[0], Modes[^1] });
        return FaultCatalog.All()
            .Where(f => !f.IsValidControl)
            .SelectMany(f => PatternsOf(f).Select(p => (Pattern: p, Fault: f)))
            .Where(x => IsPattern(x.Pattern))
            .GroupBy(x => x.Pattern, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g =>
                {
                    var faults = g.Select(x => x.Fault).ToList();
                    var silent = faults.Where(f => outcomes[(f.Id, Modes[0].Name)] is Outcome.Slipped or Outcome.UserCodeLost).ToList();
                    return new PatternFaults(
                        faults.Count,
                        faults.Count(f => IsCaught(outcomes[(f.Id, Modes[^1].Name)])),
                        silent.Count,
                        silent.Count(f => IsCaught(outcomes[(f.Id, Modes[^1].Name)])));
                },
                StringComparer.Ordinal);
    }

    private static IEnumerable<string> PatternsOf(Fault fault)
        => fault.Model.GetProperty("patterns").EnumerateArray()
            .Select(p => p.GetProperty("pattern").GetString()!)
            .Distinct(StringComparer.Ordinal);

    private static bool IsCaught(Outcome o) => o is Outcome.Model or Outcome.Reconciler or Outcome.Compiler;

    private static async Task<Dictionary<(string FaultId, string Mode), Outcome>> EvaluateAsync(Bench bench, IReadOnlyList<Mode> modes)
    {
        var realBuild = new RoslynStaticVerifier();
        var pipelines = modes.ToDictionary(
            m => m,
            m => bench.Pipeline(m.Options, m.LegacyVerifier ? RoslynStaticVerifier.Legacy() : new RoslynStaticVerifier()));

        var outcomes = new Dictionary<(string, string), Outcome>();
        foreach (var fault in FaultCatalog.All())
        {
            var context = fault.RegenerateOverPreviousOutput ? await WithPreviousOutput(bench, fault) : fault.Context;
            foreach (var mode in modes)
            {
                var modeContext = mode.LegacyVerifier ? context with { References = context.References.Concat(LegacyApiReferences()).ToList() } : context;
                var result = await pipelines[mode].GenerateAsync(fault.Model, modeContext);
                outcomes[(fault.Id, mode.Name)] = await Classify(fault, result, context, realBuild);
            }
        }
        return outcomes;
    }

    public static async Task<string> RunAsync(Bench bench)
    {
        var faults = FaultCatalog.All();
        var byName = await EvaluateAsync(bench, Modes);
        var outcomes = faults.SelectMany(f => Modes.Select(m => (f, m))).ToDictionary(x => x, x => byName[(x.f.Id, x.m.Name)]);

        var real = faults.Where(f => !f.IsValidControl).ToList();
        var valid = faults.Where(f => f.IsValidControl).ToList();
        var report = new StringBuilder();

        report.AppendLine("## B / C. Seeded mistakes: where they are caught");
        report.AppendLine();
        report.AppendLine($"{real.Count} seeded mistakes and {valid.Count} correct models (controls), each run through every mode. " +
                          "Output that a mode lets through is written to the project the way a template engine would (overwriting files at the same path) and compiled like the project's real build.");
        report.AppendLine();
        report.AppendLine("**Read this as a check that each safeguard works, not as a real-world catch rate.** The mistakes were written by the same people who wrote the checks, " +
                          "one or more per check, so a high score is expected. How often real users make each kind of mistake is not measured here.");
        report.AppendLine();
        AppendPracticalSummary(report, real, outcomes);
        report.AppendLine("| Mode | What runs |");
        report.AppendLine("|---|---|");
        foreach (var m in Modes) report.AppendLine($"| {m.Name} | {m.Description} |");
        report.AppendLine();

        report.AppendLine("| Mode | Caught before writing | …in model checks | …in reconciler | …by compiler | Fails at build | Slipped through | of which overwrote user code | Correct models accepted | False alarms |");
        report.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var m in Modes)
        {
            int Count(Outcome o, IEnumerable<Fault> set) => set.Count(f => outcomes[(f, m)] == o);
            var caught = Count(Outcome.Model, real) + Count(Outcome.Reconciler, real) + Count(Outcome.Compiler, real);
            var lost = Count(Outcome.UserCodeLost, real);
            var slipped = Count(Outcome.Slipped, real) + lost;
            int byModel = Count(Outcome.Model, real), byReconciler = Count(Outcome.Reconciler, real), byCompiler = Count(Outcome.Compiler, real);
            int atBuild = Count(Outcome.Build, real), accepted = Count(Outcome.Accepted, valid), falseAlarms = Count(Outcome.FalseAlarm, valid);
            report.AppendLine(Invariant($"| {m.Name} | **{caught}/{real.Count} ({100.0 * caught / real.Count:0}%)** | {byModel} | {byReconciler} | {byCompiler} | {atBuild} | {slipped} | {lost} | {accepted}/{valid.Count} | {falseAlarms} |"));
        }

        report.AppendLine();
        report.AppendLine("Per case (M = model checks, R = reconciler, C = compiler, all before writing; B = fails at build; S = slipped through; L = user code overwritten; ✓ = correct model accepted; ✗ = false alarm):");
        report.AppendLine();
        report.AppendLine("| Case | Mistake | " + string.Join(" | ", Modes.Select(m => m.Name)) + " |");
        report.AppendLine("|---|---|" + string.Concat(Modes.Select(_ => "---|")));
        foreach (var f in faults)
            report.AppendLine($"| {f.Id} | {f.Description} | " + string.Join(" | ", Modes.Select(m => Code(outcomes[(f, m)]))) + " |");
        report.AppendLine();
        return report.ToString();
    }

    /// <summary>
    /// What the stages are worth in practice, split by what would happen without them:
    /// mistakes that break the build anyway (PatternGen only reports them earlier) and mistakes that do not (PatternGen prevents harm).
    /// </summary>
    private static void AppendPracticalSummary(StringBuilder report, List<Fault> real, Dictionary<(Fault, Mode), Outcome> outcomes)
    {
        Mode engine = Modes[0], full = Modes[^1];

        var buildAnyway = real.Where(f => outcomes[(f, engine)] == Outcome.Build).ToList();
        var silent = real.Where(f => outcomes[(f, engine)] is Outcome.Slipped or Outcome.UserCodeLost).ToList();
        var engineCaught = real.Count(f => IsCaught(outcomes[(f, engine)]));
        var buildEarly = buildAnyway.Count(f => IsCaught(outcomes[(f, full)]));
        var buildByModel = buildAnyway.Count(f => outcomes[(f, full)] is Outcome.Model or Outcome.Reconciler);
        var silentCaught = silent.Count(f => IsCaught(outcomes[(f, full)]));

        report.AppendLine("What the safeguards add over a plain template engine:");
        report.AppendLine();
        report.AppendLine("| Without PatternGen's checks, the mistake… | Cases | With all checks on |");
        report.AppendLine("|---|---:|---|");
        report.AppendLine(Invariant($"| …is rejected anyway (JSON/key errors) | {engineCaught} | same |"));
        report.AppendLine(Invariant($"| …breaks the project's build | {buildAnyway.Count} | {buildEarly} reported before any file is written, {buildByModel} of them with a model error (PG code) that names the model field instead of a compiler error in generated code. **This is earlier feedback, not prevented harm:** the build would catch these too. |"));
        report.AppendLine(Invariant($"| …builds, but the code is wrong or hand-written code is overwritten | {silent.Count} | **{silentCaught}/{silent.Count} prevented.** These are the cases where the checks prevent real damage. |"));
        report.AppendLine();
        report.AppendLine("The full pipeline compiles the output the same way the real build does, so it reports every mistake that would break the build by design. " +
                          "The meaningful numbers are the silent cases in the last row and the false-alarm column below.");
        report.AppendLine();
    }

    private static async Task<Outcome> Classify(Fault fault, PipelineResult result, ProjectContext project, RoslynStaticVerifier realBuild)
    {
        if (!result.Success)
        {
            if (fault.IsValidControl) return Outcome.FalseAlarm;
            var first = result.Diagnostics.First(d => d.Severity == DiagnosticSeverity.Error);
            return first.Id is "PG0015" or "PG0016" ? Outcome.Reconciler
                : first.Id.StartsWith("PG", StringComparison.Ordinal) ? Outcome.Model
                : Outcome.Compiler;
        }
        if (fault.IsValidControl) return Outcome.Accepted;

        // Write the files naively at their relative paths (later files win), then build the project.
        var written = result.Files.GroupBy(f => Normalize(f.RelativePath)).Select(g => g.Last()).ToList();
        var writtenPaths = written.Select(f => Normalize(f.RelativePath)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var overwritten = project.SourceFiles.Where(s => writtenPaths.Contains(Normalize(s.Path))).ToList();
        var remaining = project.SourceFiles.Where(s => !writtenPaths.Contains(Normalize(s.Path))).ToList();

        var build = await realBuild.VerifyAsync(project with { SourceFiles = remaining }, written);
        if (build.HasErrors) return Outcome.Build;
        if (overwritten.Any(s => !GeneratedFileHeader.IsPresent(s.Content))) return Outcome.UserCodeLost;
        // When overwriting is the only harm and the reconciler left the user's file alone, it was handled.
        return fault.OnlyHarmIsOverwrite && result.Diagnostics.Any(d => d.Id == "PG0017") ? Outcome.Reconciler : Outcome.Slipped;
    }

    /// <summary>The project after a first, successful generation: the output written next to the sources.</summary>
    private static async Task<ProjectContext> WithPreviousOutput(Bench bench, Fault fault)
    {
        var first = await bench.Pipeline().GenerateAsync(fault.Model, fault.Context);
        return fault.Context with
        {
            SourceFiles = fault.Context.SourceFiles
                .Concat(first.Files.Select(f => new SourceFileDto { Path = f.RelativePath, Content = f.Content }))
                .ToList()
        };
    }

    /// <summary>
    /// The previous verifier used every assembly loaded by the API process, which hosts ASP.NET Core.
    /// The bench is not an ASP.NET process, so the ASP.NET shared framework is added to reproduce that.
    /// </summary>
    private static IReadOnlyList<string> LegacyApiReferences()
    {
        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var version = Path.GetFileName(runtimeDir);
        var aspnet = Path.Combine(Directory.GetParent(runtimeDir)!.Parent!.FullName, "Microsoft.AspNetCore.App");
        if (!Directory.Exists(aspnet)) return Array.Empty<string>();
        var dir = Directory.EnumerateDirectories(aspnet)
            .Where(d => Path.GetFileName(d).StartsWith(version.Split('.')[0] + ".", StringComparison.Ordinal))
            .OrderByDescending(d => d, StringComparer.Ordinal)
            .FirstOrDefault();
        return dir is null ? Array.Empty<string>() : Directory.EnumerateFiles(dir, "*.dll").Where(IsManaged).ToList();
    }

    private static bool IsManaged(string file)
    {
        using var stream = File.OpenRead(file);
        using var pe = new System.Reflection.PortableExecutable.PEReader(stream);
        return pe.HasMetadata;
    }

    private static string Normalize(string path) => path.Replace('\\', '/');

    private static string Code(Outcome o) => o switch
    {
        Outcome.Model => "M",
        Outcome.Reconciler => "R",
        Outcome.Compiler => "C",
        Outcome.Build => "**B**",
        Outcome.Slipped => "**S**",
        Outcome.UserCodeLost => "**L**",
        Outcome.Accepted => "✓",
        _ => "**✗**"
    };
}
