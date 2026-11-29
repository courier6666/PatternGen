using System.Globalization;
using System.Text;
using PatternGen.Bench;

// Measurements for PatternGen, each against a baseline:
//   effort  A: model written vs. the C# that would otherwise be hand-written (tokens), project share
//   faults  B/C: seeded mistakes through a plain template engine, the previous pipeline and each stage
//   time    pipeline time per sample and for the whole sample app
//
//   dotnet run -c Release --project tools/PatternGen.Bench [-- --only effort|faults|time] [--runs 7] [--out bench.md]

var runs = ArgValue("--runs") is { } r ? int.Parse(r, CultureInfo.InvariantCulture) : 5;
var only = ArgValue("--only");
var outFile = ArgValue("--out");

var bench = new Bench(runs);
var report = new StringBuilder("# PatternGen measurements\n\n");
// Time first, so its cold measurement is really the first pipeline run in the process.
var time = only is null or "time" ? await TimingReport.RunAsync(bench) : string.Empty;
if (only is null or "effort") report.Append(await EffortReport.RunAsync(bench));
if (only is null or "faults") report.Append(await FaultInjectionReport.RunAsync(bench));
report.Append(time);

Console.Write(report);
if (outFile is not null)
    File.WriteAllText(outFile, report.ToString());

string? ArgValue(string name)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}
