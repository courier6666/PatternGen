using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using PatternGen.Core.Catalog;
using PatternGen.Core.Generation.Output;
using PatternGen.Core.Pipeline;
using static PatternGen.Bench.Bench;

namespace PatternGen.Bench;

/// <summary>
/// Baseline A, hand-written code: what the developer writes with PatternGen (the model) against what they would
/// write without it (the C# the generator produces), per template, next to what the model buys in checks.
/// <para>
/// Both sides are counted the same way, in <em>content tokens</em>: words and literals a person actually chooses.
/// Punctuation is ignored on both sides (C# <c>{ } ; ( ) , . =&gt;</c>, JSON <c>{ } [ ] : , "</c>), because editors
/// and IDEs type most of it. C# <c>using</c> directives and the namespace declaration are ignored too, since the IDE
/// adds them. JSON string values are lexed like C#, so <c>"decimal amount"</c> counts as two tokens, not one.
/// JSON property names are counted: the developer types them.
/// </para>
/// </summary>
internal static class EffortReport
{
    /// <summary>Within ±this many percent, a template neither saves nor costs tokens in any meaningful way.</summary>
    private const double BreakEven = 10;

    private sealed record TemplateRow(string Pattern, int Samples, int Model, int Generated, int Scaffold)
    {
        public int Code => Generated + Scaffold;

        public double SavedPct => Code == 0 ? double.NegativeInfinity : 100.0 * (1 - (double)Model / Code);
    }

    public static async Task<string> RunAsync(Bench bench)
    {
        var pipeline = bench.Pipeline();
        var samples = new List<(string Pattern, int Model, int Generated, int Scaffold, int OldModel, int OldCode)>();
        foreach (var (name, model, context) in bench.Samples())
        {
            var result = await pipeline.GenerateAsync(model, context);
            samples.Add((
                name.Split('/')[0],
                JsonTokens(model),
                result.Files.Where(f => !f.Scaffold).Sum(f => CSharpTokens(f.Content)),
                result.Files.Where(f => f.Scaffold).Sum(f => CSharpTokens(f.Content)),
                NaiveJsonTokens(model),
                result.Files.Sum(f => AllCSharpTokens(f.Content))));
        }

        var rows = samples.GroupBy(s => s.Pattern, StringComparer.Ordinal)
            .Select(g => new TemplateRow(g.Key, g.Count(), g.Sum(s => s.Model), g.Sum(s => s.Generated), g.Sum(s => s.Scaffold)))
            .OrderByDescending(r => r.SavedPct)
            .ToList();
        var all = new TemplateRow("All patterns", samples.Count, rows.Sum(r => r.Model), rows.Sum(r => r.Generated), rows.Sum(r => r.Scaffold));
        var faults = await FaultInjectionReport.PerPatternAsync(bench);
        var validated = PatternComponents.Validators().Select(v => v.PatternType).ToHashSet(StringComparer.Ordinal);

        var report = new StringBuilder();
        report.AppendLine("## A. Effort: which patterns save typing, and what the others buy instead");
        report.AppendLine();
        report.AppendLine($"Covers the design-pattern templates only. {List(NonPatterns.Order(StringComparer.Ordinal).ToList())} is left out: it generates the model's own classes (properties, signatures), not a pattern.");
        report.AppendLine();

        // ---- Headline ----
        var savers = rows.Where(r => r.SavedPct >= BreakEven).Select(r => r.Pattern).ToList();
        var even = rows.Where(r => Math.Abs(r.SavedPct) < BreakEven).Select(r => r.Pattern).ToList();
        var costers = rows.Where(r => r.SavedPct <= -BreakEven).Select(r => r.Pattern).ToList();
        report.AppendLine(Invariant($"> **Across all {all.Samples} pattern samples, writing the model instead of the C# saves {Signed(all.SavedPct)} of the typing.** ") +
                          $"Typing is a modest win at best. {List(savers)} {Verb(savers, "saves", "save")} tokens; {List(even)} {Verb(even, "breaks", "break")} even; {List(costers)} {Verb(costers, "needs", "need")} " +
                          $"*more* tokens than the code {Verb(costers, "it replaces", "they replace")}. For those, the extra tokens buy checks that run before any file is written: " +
                          "the pattern's specification rules, its validator and project-aware Roslyn verification.");
        report.AppendLine();

        // ---- Table 1: tokens per template ----
        report.AppendLine("### Tokens per pattern");
        report.AppendLine();
        report.AppendLine("| | Pattern | Samples | Model you write | C# it replaces | of which scaffold | Typing saved |");
        report.AppendLine("|:-:|---|---:|---:|---:|---:|---:|");
        foreach (var r in rows)
            report.AppendLine(Invariant($"| {Icon(r.SavedPct)} | **{r.Pattern}** | {r.Samples} | {r.Model} | {r.Code} | {r.Scaffold} | **{Signed(r.SavedPct)}** |"));
        report.AppendLine(Invariant($"| | *{all.Pattern}* | {all.Samples} | {all.Model} | {all.Code} | {all.Scaffold} | **{Signed(all.SavedPct)}** |"));
        report.AppendLine();
        report.AppendLine(Invariant($"✅ saves ≥ {BreakEven:0}% · ➖ within ±{BreakEven:0}% (break-even) · ❌ costs ≥ {BreakEven:0}% more than writing the C#. ") +
                          Invariant($"Counting only regenerated code (no scaffolds), the total is {Signed(Pct(all.Model, all.Generated))}."));
        report.AppendLine();

        // ---- Table 2: the trade ----
        report.AppendLine("### The trade: what each pattern's model buys");
        report.AppendLine();
        report.AppendLine("Every template also gets the shared entity checks (C# names, keywords, types), the output reconciler (conflicts, overwriting hand-written files) " +
                          "and Roslyn verification against the project's target framework, language version and references. The template-specific checks:");
        report.AppendLine();
        report.AppendLine("| | Pattern | Typing saved | Specification rules | Constraint checks | Validator | Seeded mistakes caught before writing | …that would otherwise build and go wrong silently |");
        report.AppendLine("|:-:|---|---:|---|---|:-:|---:|---:|");
        foreach (var r in rows)
        {
            bench.Catalog.TryGet(r.Pattern, out var manifest);
            var spec = manifest?.Specification is { Count: > 0 } s ? string.Join(", ", s.Select(Format)) : "—";
            var constraints = manifest?.ConstraintChecks is { Count: > 0 } c ? string.Join(", ", c.Select(kv => $"`{kv.Key}`")) : "—";
            var f = faults.TryGetValue(r.Pattern, out var pf) ? pf : new FaultInjectionReport.PatternFaults(0, 0, 0, 0);
            report.AppendLine(Invariant(
                $"| {Icon(r.SavedPct)} | **{r.Pattern}** | {Signed(r.SavedPct)} | {spec} | {constraints} | {(validated.Contains(r.Pattern) ? "✔" : "—")} | {f.CaughtBeforeWriting}/{f.Mistakes} | {(f.Silent == 0 ? "—" : $"{f.SilentPrevented}/{f.Silent} prevented")} |"));
        }
        report.AppendLine();
        if (costers.Count > 0)
        {
            report.AppendLine($"**Where the model costs more than the code ({List(costers)}),** the cost is the price of the checks: the model names every role and type, " +
                              "so the pipeline can check them against the pattern and the project before writing anything. A template engine would write the files and leave the mistakes to the build, or miss them. " +
                              "Section B / C shows each seeded mistake in detail.");
            report.AppendLine();
        }

        // ---- Finished project ----
        // Files generated by non-pattern templates (Generated/Entity/...) are left out of the shares and noted separately.
        static bool FromNonPattern(string path) => NonPatterns.Any(t => path.StartsWith($"Generated/{t}/", StringComparison.OrdinalIgnoreCase));
        var app = bench.SampleAppContext().SourceFiles;
        var allGenerated = app.Where(f => GeneratedFileHeader.IsPresent(f.Content)).ToList();
        var generatedFiles = allGenerated.Where(f => !FromNonPattern(f.Path)).ToList();
        var nonPatternFiles = allGenerated.Where(f => FromNonPattern(f.Path)).ToList();
        var handWritten = app.Where(f => !GeneratedFileHeader.IsPresent(f.Content)).ToList();
        int genTokens = generatedFiles.Sum(f => CSharpTokens(f.Content)), handTokens = handWritten.Sum(f => CSharpTokens(f.Content));
        int genLines = generatedFiles.Sum(f => MeaningfulLines(f.Content)), handLines = handWritten.Sum(f => MeaningfulLines(f.Content));
        var modelTokens = JsonTokens(bench.MergedModel());

        report.AppendLine("### A finished project (examples/PatternGen.SampleApp)");
        report.AppendLine();
        report.AppendLine("| | Files | Lines | Content tokens | Share |");
        report.AppendLine("|---|---:|---:|---:|---:|");
        report.AppendLine(Invariant($"| Regenerated by the pattern templates | {generatedFiles.Count} | {genLines} | {genTokens} | {Share(genTokens, genTokens + handTokens)} |"));
        report.AppendLine(Invariant($"| Hand-written (incl. filled-in scaffolds, demos) | {handWritten.Count} | {handLines} | {handTokens} | {Share(handTokens, genTokens + handTokens)} |"));
        report.AppendLine(Invariant($"| The pattern models behind the regenerated code | — | — | {modelTokens} | — |"));
        report.AppendLine();
        report.AppendLine(Invariant($"Net typing: {Signed(genTokens - modelTokens)} tokens ({Signed(100.0 * (genTokens - modelTokens) / (genTokens + handTokens))} of the whole project). ") +
                          Invariant($"What the project gets instead is that {Share(genTokens, genTokens + handTokens)} of its code stays in sync with the model and is re-verified on every regeneration. ") +
                          Invariant($"Not counted: {nonPatternFiles.Count} files ({nonPatternFiles.Sum(f => CSharpTokens(f.Content))} tokens) generated by the Entity template, which is not a design pattern."));
        report.AppendLine();

        // ---- Method ----
        int oldModel = samples.Sum(s => s.OldModel), oldCode = samples.Sum(s => s.OldCode);
        report.AppendLine("<details><summary>How tokens are counted</summary>");
        report.AppendLine();
        report.AppendLine("Both sides count **content tokens**: identifiers, keywords and literals. Punctuation is ignored in both C# and JSON, because the editor types most of it. " +
                          "C# `using` directives and namespace declarations are ignored, since the IDE adds them. JSON property names count, and string values are split like C# (`\"decimal amount\"` = 2). " +
                          "*Scaffold* = files generated once; you write the bodies and own them afterwards.");
        report.AppendLine();
        report.AppendLine(Invariant($"An earlier version counted every C# token including punctuation, against JSON names and values only, with each string value as one token. ") +
                          Invariant($"That gave {(double)oldCode / oldModel:0.00} C# tokens per model token and {Signed(Pct(oldModel, oldCode))} saved. It overstated the saving because it counted punctuation on the C# side only."));
        report.AppendLine();
        report.AppendLine("</details>");
        report.AppendLine();
        return report.ToString();
    }

    private static string Verb(IReadOnlyList<string> names, string singular, string plural) => names.Count == 1 ? singular : plural;

    private static string Icon(double savedPct) => savedPct >= BreakEven ? "✅" : savedPct <= -BreakEven ? "❌" : "➖";

    private static string Format(SpecificationCheck check) => $"`{check.Name}({string.Join(", ", check.Args)})`";

    private static string List(IReadOnlyList<string> names) => names.Count switch
    {
        0 => "no template",
        1 => names[0],
        _ => string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1]
    };

    /// <summary>Share of tokens not typed: 1 − model / (C# it replaces). Negative = the model is longer than the code.</summary>
    private static double Pct(int model, int code) => code == 0 ? double.NegativeInfinity : 100.0 * (1 - (double)model / code);

    private static string Signed(double value) => double.IsInfinity(value) ? "n/a" : Invariant($"{(value > 0 ? "+" : value < 0 ? "−" : "")}{Math.Abs(value):0}%");

    private static string Signed(int value) => Invariant($"{(value > 0 ? "+" : value < 0 ? "−" : "")}{Math.Abs(value)}");

    private static string Share(int part, int whole) => whole == 0 ? "n/a" : Invariant($"{100.0 * part / whole:0}%");

    /// <summary>C# content tokens: no punctuation, no using directives, no namespace declaration.</summary>
    public static int CSharpTokens(string code)
    {
        var root = CSharpSyntaxTree.ParseText(code).GetRoot();
        return root.DescendantTokens().Count(t => IsContent(t) && !IsBoilerplate(t));
    }

    /// <summary>JSON content tokens: property names, plus string values lexed like C#; numbers, booleans and null count 1.</summary>
    public static int JsonTokens(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().Sum(p => 1 + JsonTokens(p.Value)),
        JsonValueKind.Array => element.EnumerateArray().Sum(JsonTokens),
        JsonValueKind.String => Math.Max(1, SyntaxFactory.ParseTokens(element.GetString() ?? string.Empty).Count(IsContent)),
        _ => 1
    };

    private static bool IsContent(SyntaxToken t)
        => !t.IsKind(SyntaxKind.EndOfFileToken) && !SyntaxFacts.IsPunctuation(t.Kind());

    private static bool IsBoilerplate(SyntaxToken t)
        => t.Parent?.AncestorsAndSelf().Any(n => n is UsingDirectiveSyntax) == true
           || t.Parent?.AncestorsAndSelf().OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault() is { } ns
              && (t == ns.NamespaceKeyword || ns.Name.Span.Contains(t.Span));

    // The earlier, asymmetric metric, kept only for the comparison note.
    private static int AllCSharpTokens(string code)
        => SyntaxFactory.ParseTokens(code).Count(t => !t.IsKind(SyntaxKind.EndOfFileToken));

    private static int NaiveJsonTokens(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().Sum(p => 1 + NaiveJsonTokens(p.Value)),
        JsonValueKind.Array => element.EnumerateArray().Sum(NaiveJsonTokens),
        _ => 1
    };
}
