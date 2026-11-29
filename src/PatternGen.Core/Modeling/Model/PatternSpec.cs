namespace PatternGen.Core.Modeling.Model;

public sealed record PatternSpec
{
    public string Pattern { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    /// <summary>Namespace for this pattern's files ("" = global). Null = use the model's, or infer it.</summary>
    public string? Namespace { get; init; }

    public IReadOnlyDictionary<string, object?> Roles { get; init; }
        = new Dictionary<string, object?>();

    public IReadOnlyDictionary<string, object?> Options { get; init; }
        = new Dictionary<string, object?>();

    public IReadOnlyDictionary<string, object?> Constraints { get; init; }
        = new Dictionary<string, object?>();

    public IReadOnlyList<string> Usings { get; init; } = Array.Empty<string>();
}
