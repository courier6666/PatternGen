using System.Collections.Generic;

namespace PatternGen.Contracts;

public sealed record GenerateResponse
{
    public bool Success { get; init; }

    public IReadOnlyList<GeneratedFile> Files { get; init; } = System.Array.Empty<GeneratedFile>();

    public IReadOnlyList<DiagnosticDto> Diagnostics { get; init; } = System.Array.Empty<DiagnosticDto>();
}
