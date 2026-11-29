namespace PatternGen.Core.Modeling.Model;

public sealed record AttributeArg
{
    public string? Name { get; init; }

    public object? Value { get; init; }
}
