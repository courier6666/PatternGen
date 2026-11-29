using System.Diagnostics;
using System.Text;
using PatternGen.Contracts;
using PatternGen.Core.Generation.Output;
using PatternGen.Core.Pipeline;
using static PatternGen.Bench.Bench;

namespace PatternGen.Bench;

/// <summary>Pipeline time per sample (cold and warm) and for the whole sample app.</summary>
internal static class TimingReport
{
    public static async Task<string> RunAsync(Bench bench)
    {
        var pipeline = bench.Pipeline();
        var report = new StringBuilder();
        report.AppendLine("## Time");
        report.AppendLine();
        report.AppendLine($"In-process pipeline, median of {bench.Runs} warm runs. The first sample's cold time includes loading reference assemblies and JIT-compiling Roslyn.");
        report.AppendLine();
        report.AppendLine("| Pattern | Samples | Avg warm ms | Max warm ms |");
        report.AppendLine("|---|---:|---:|---:|");

        var rows = new List<(string Pattern, double Warm)>();
        double? firstCold = null;
        foreach (var (name, model, context) in bench.Samples())
        {
            var (cold, result) = await Time(() => pipeline.GenerateAsync(model, context));
            firstCold ??= cold;
            if (!result.Success)
                throw new InvalidOperationException($"{name}: {string.Join("; ", result.Diagnostics.Select(d => $"{d.Id} {d.Message}"))}");

            var warm = new List<double>();
            for (int i = 0; i < bench.Runs; i++)
                warm.Add((await Time(() => pipeline.GenerateAsync(model, context))).Ms);
            rows.Add((name.Split('/')[0], Median(warm)));
        }

        foreach (var g in rows.GroupBy(r => r.Pattern).OrderBy(g => g.Key, StringComparer.Ordinal))
            report.AppendLine(Invariant($"| {g.Key} | {g.Count()} | {g.Average(r => r.Warm):0.0} | {g.Max(r => r.Warm):0.0} |"));

        var appContext = bench.SampleAppContext();
        var merged = bench.MergedModel(includeNonPatterns: true); // the real app also needs the Entity output
        var appTimes = new List<double>();
        PipelineResult? appResult = null;
        for (int i = 0; i < bench.Runs; i++)
        {
            var (ms, res) = await Time(() => pipeline.GenerateAsync(merged, appContext));
            appTimes.Add(ms);
            appResult = res;
        }

        report.AppendLine();
        report.AppendLine(Invariant($"First request (cold): {firstCold:0} ms."));
        report.AppendLine(Invariant($"Whole sample app: {appResult!.Files.Count} files from {merged.GetProperty("patterns").GetArrayLength()} template uses (including Entity, which the app needs), verified against {appContext.SourceFiles.Count} source files in {Median(appTimes):0} ms; success: {appResult.Success}."));
        report.AppendLine();
        return report.ToString();
    }

    private static async Task<(double Ms, PipelineResult Result)> Time(Func<Task<PipelineResult>> action)
    {
        var sw = Stopwatch.StartNew();
        var result = await action();
        return (sw.Elapsed.TotalMilliseconds, result);
    }
}
