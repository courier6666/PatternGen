namespace PatternGen.Core.Modeling.Model;

public sealed record Entity
{
    public string Name { get; init; } = string.Empty;

    public IReadOnlyList<string> Usings { get; init; } = Array.Empty<string>();

    public EntityKind Type { get; init; } = EntityKind.Class;

    public IReadOnlyList<PropertyDef> Properties { get; init; } = Array.Empty<PropertyDef>();

    public IReadOnlyList<MethodDef> Methods { get; init; } = Array.Empty<MethodDef>();

    public string? BaseClass { get; init; }

    public IReadOnlyList<string> Interfaces { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AttributeDef> Attributes { get; init; } = Array.Empty<AttributeDef>();
}
