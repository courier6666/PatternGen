using PatternGen.Contracts;

namespace PatternGen.Core.Verification;

public sealed record VerificationResult(IReadOnlyList<DiagnosticDto> Diagnostics)
{
    public bool HasErrors => Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);
}
