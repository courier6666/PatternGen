namespace PatternGen.Contracts;

public sealed record ValidateRequest
{
    public object? Model { get; init; }

    /// <summary>Optional. When present, checks that depend on the project (existing types) are evaluated too.</summary>
    public ProjectContext? ProjectContext { get; init; }
}
