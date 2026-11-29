namespace PatternGen.Contracts;

public sealed record DiagnosticDto
{
    public DiagnosticSeverity Severity { get; init; }

    public string Id { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string? File { get; init; }

    public int? Line { get; init; }

    public int? Column { get; init; }

    /// <summary>Where the problem is: one of the <see cref="DiagnosticOrigin"/> values.</summary>
    public string? Origin { get; init; }
}
