namespace PatternGen.Core.Modeling.Model;

public sealed record ParamDef
{
    public string Name { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;
}
