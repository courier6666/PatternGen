namespace PatternGen.Core.Pipeline;

/// <summary>
/// Switches for the pipeline stages. Everything is on by default; turning stages off exists for measurement
/// (ablation: what each stage contributes), not for production use.
/// </summary>
public sealed record PipelineOptions
{
    public static PipelineOptions Full { get; } = new();

    /// <summary>Per-pattern IPatternValidator checks (names, option values).</summary>
    public bool PatternValidators { get; init; } = true;

    /// <summary>The pattern.json specification predicates (IsClass, IsInterface, NotSame, ...).</summary>
    public bool Specification { get; init; } = true;

    /// <summary>constraintChecks: constraints evaluated as predicates.</summary>
    public bool ConstraintChecks { get; init; } = true;

    /// <summary>OutputReconciler: duplicates, type conflicts, scaffold skipping, stale generated files.</summary>
    public bool Reconcile { get; init; } = true;

    /// <summary>Roslyn verification against the project context.</summary>
    public bool Verify { get; init; } = true;
}
