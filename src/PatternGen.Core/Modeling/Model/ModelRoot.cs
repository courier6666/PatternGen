namespace PatternGen.Core.Modeling.Model;

public sealed record ModelRoot
{
    /// <summary>Namespace for generated code; overridden per pattern. Null = infer it.</summary>
    public string? Namespace { get; init; }

    public IReadOnlyList<string> Usings { get; init; } = Array.Empty<string>();

    public IReadOnlyList<Entity> Entities { get; init; } = Array.Empty<Entity>();

    public IReadOnlyList<PatternSpec> Patterns { get; init; } = Array.Empty<PatternSpec>();
}
