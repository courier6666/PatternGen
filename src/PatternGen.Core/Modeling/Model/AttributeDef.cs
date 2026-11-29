namespace PatternGen.Core.Modeling.Model;

public sealed record AttributeDef
{
    public string Type { get; init; } = string.Empty;

    public IReadOnlyList<AttributeArg> Arguments { get; init; } = Array.Empty<AttributeArg>();
}
