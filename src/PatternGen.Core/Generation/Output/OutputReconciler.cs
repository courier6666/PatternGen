using PatternGen.Contracts;
using PatternGen.Core.Modeling.Validation;
using PatternGen.Core.Projects;

namespace PatternGen.Core.Generation.Output;

/// <summary>
/// Fits the generated files into the project before verification:
/// <list type="number">
/// <item>Project files that an earlier generation produced (PatternGen header) and that are being produced
/// again are dropped from the verification context: they are about to be overwritten.</item>
/// <item>Identical files generated twice (two patterns sharing an interface) are merged; different contents
/// for one path are an error (PG0015).</item>
/// <item>A scaffold is skipped (PG0017, info) when the project already has a file of that name, or already
/// declares one of its types in hand-written code: the user owns that code.</item>
/// <item>A generated type that the project or another generated file already declares is an error (PG0016),
/// unless every declaration is partial.</item>
/// </list>
/// </summary>
public sealed class OutputReconciler
{
    public ReconcileResult Reconcile(IReadOnlyList<GeneratedFile> generated, IReadOnlyList<SourceFileDto> projectSources)
    {
        var diagnostics = new ValidationResult();

        // 1. Drop stale copies of files that are regenerated now.
        var regeneratedNames = generated.Where(f => !f.Scaffold).Select(f => FileName(f.RelativePath))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sources = projectSources
            .Where(s => !(GeneratedFileHeader.IsPresent(s.Content) && regeneratedNames.Contains(FileName(s.Path))))
            .ToList();

        // 2. Merge duplicates, reject conflicting paths.
        var files = new List<GeneratedFile>();
        foreach (var group in generated.GroupBy(f => Normalize(f.RelativePath), StringComparer.OrdinalIgnoreCase))
        {
            var first = group.First();
            var conflicting = group.FirstOrDefault(f => f.Content != first.Content);
            if (conflicting is not null)
            {
                diagnostics.Add(GeneratedError(
                    PgErrorCode.OutputPathConflict,
                    $"'{first.RelativePath}' is generated twice with different content (patterns {first.Pattern} and {conflicting.Pattern}). " +
                    "Give the roles different names, or make both patterns produce the same code.",
                    first.RelativePath));
                continue;
            }
            files.Add(first);
        }

        // 3. Skip scaffolds the user already owns.
        var projectIndex = ProjectTypeIndex.Build(sources.Select(s => (s.Path, s.Content)));
        var projectFileNames = sources.Select(s => FileName(s.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var kept = new List<GeneratedFile>();
        foreach (var file in files)
        {
            if (file.Scaffold)
            {
                var reason = projectFileNames.Contains(FileName(file.RelativePath))
                    ? $"the project already has a file named {FileName(file.RelativePath)}"
                    : ProjectTypeIndex.Scan(file.RelativePath, file.Content)
                        .SelectMany(t => projectIndex.Find(t.QualifiedName).Where(p => !p.IsGeneratedByPatternGen))
                        .Select(p => $"{p.QualifiedName} already exists in {p.Path}")
                        .FirstOrDefault();
                if (reason is not null)
                {
                    diagnostics.Add(new PgDiagnostic
                    {
                        Severity = DiagnosticSeverity.Info,
                        Id = PgErrorCode.ScaffoldSkipped,
                        Message = $"Scaffold '{file.RelativePath}' was not generated: {reason}.",
                        Path = file.RelativePath,
                        Origin = DiagnosticOrigin.Generated
                    });
                    continue;
                }
            }
            kept.Add(file);
        }

        // 4. Type conflicts with the project and between generated files.
        var declared = projectIndex.Types.ToList();
        foreach (var file in kept)
        {
            var types = ProjectTypeIndex.Scan(file.RelativePath, file.Content);
            foreach (var type in types)
            {
                var clash = declared.FirstOrDefault(d => d.QualifiedName == type.QualifiedName && !(d.IsPartial && type.IsPartial));
                if (clash is not null)
                {
                    diagnostics.Add(GeneratedError(
                        PgErrorCode.TypeAlreadyExists,
                        $"'{file.RelativePath}' ({file.Pattern}) declares {type.QualifiedName}, which already exists in {clash.Path}. " +
                        "Rename the role, remove the existing type, or declare both as partial.",
                        file.RelativePath));
                }
            }
            declared.AddRange(types);
        }

        return new ReconcileResult(kept, sources, diagnostics);
    }

    private static PgDiagnostic GeneratedError(string id, string message, string path)
        => PgDiagnostic.Error(id, message, path) with { Origin = DiagnosticOrigin.Generated };

    private static string Normalize(string path) => path.Replace('\\', '/');

    private static string FileName(string path) => Path.GetFileName(Normalize(path));
}
