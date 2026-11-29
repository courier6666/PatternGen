using PatternGen.Contracts;

namespace PatternGen.Core.Verification;

public interface IStaticVerifier
{
    Task<VerificationResult> VerifyAsync(
        ProjectContext context,
        IReadOnlyList<GeneratedFile> files,
        CancellationToken cancellationToken = default);
}
