namespace PatternGen.Core.Modeling.Model;

public sealed record PropertyDef
{
    public string Name { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;

    public IReadOnlyList<string> Modifiers { get; init; } = Array.Empty<string>();
}
