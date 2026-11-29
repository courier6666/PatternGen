namespace PatternGen.Core.Modeling.Model;

public sealed record MethodDef
{
    public string Name { get; init; } = string.Empty;

    public string ReturnType { get; init; } = "void";

    public IReadOnlyList<ParamDef> Params { get; init; } = Array.Empty<ParamDef>();

    public IReadOnlyList<string> Modifiers { get; init; } = Array.Empty<string>();
}
