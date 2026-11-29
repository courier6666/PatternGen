namespace PatternGen.Contracts;

public sealed record GenerateRequest
{
    public object? Model { get; init; }

    public ProjectContext ProjectContext { get; init; } = new();
}
