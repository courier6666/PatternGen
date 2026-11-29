using System.Collections.Generic;

namespace PatternGen.Contracts;

public sealed record ValidateResponse
{
    public bool Success { get; init; }

    public IReadOnlyList<DiagnosticDto> Diagnostics { get; init; } = System.Array.Empty<DiagnosticDto>();
}
