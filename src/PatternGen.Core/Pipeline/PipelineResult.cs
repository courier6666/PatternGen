using PatternGen.Contracts;

namespace PatternGen.Core.Pipeline;

public sealed record PipelineResult(
    bool Success,
    IReadOnlyList<GeneratedFile> Files,
    IReadOnlyList<DiagnosticDto> Diagnostics);
