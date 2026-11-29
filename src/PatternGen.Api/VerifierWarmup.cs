using PatternGen.Contracts;
using PatternGen.Core.Verification;

namespace PatternGen.Api;

/// <summary>
/// Pays the one-time costs of verification (loading reference assemblies, JIT-compiling Roslyn) in the
/// background at startup, so the first real request is not several seconds slower than the rest.
/// </summary>
public sealed class VerifierWarmup : BackgroundService
{
    private readonly IStaticVerifier _verifier;
    private readonly ILogger<VerifierWarmup> _logger;

    public VerifierWarmup(IStaticVerifier verifier, ILogger<VerifierWarmup> logger)
    {
        _verifier = verifier;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var started = DateTime.UtcNow;
            await _verifier.VerifyAsync(
                new ProjectContext { SourceFiles = new[] { new SourceFileDto { Path = "Warmup.cs", Content = "class Warmup { }" } } },
                Array.Empty<GeneratedFile>(),
                stoppingToken).ConfigureAwait(false);
            _logger.LogInformation("Verifier warmed up in {Ms:0} ms.", (DateTime.UtcNow - started).TotalMilliseconds);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Verifier warm-up failed; the first request will be slower.");
        }
    }
}
