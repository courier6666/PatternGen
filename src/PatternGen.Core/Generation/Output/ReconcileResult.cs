using PatternGen.Contracts;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Generation.Output;

public sealed record ReconcileResult(
    IReadOnlyList<GeneratedFile> Files,
    IReadOnlyList<SourceFileDto> ProjectSources,
    ValidationResult Diagnostics);
