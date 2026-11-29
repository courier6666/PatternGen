namespace PatternGen.Contracts;

public sealed record SourceFileDto
{
    public string Path { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;
}
