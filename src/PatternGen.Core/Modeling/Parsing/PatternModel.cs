namespace PatternGen.Core.Modeling.Parsing;

public abstract record PatternModel
{
    public string Target { get; init; } = string.Empty;

    public IReadOnlyList<string> Usings { get; init; } = Array.Empty<string>();

    public IReadOnlyDictionary<string, object?> Roles { get; init; }
        = new Dictionary<string, object?>();

    public IReadOnlyDictionary<string, object?> Options { get; init; }
        = new Dictionary<string, object?>();

    public IReadOnlyDictionary<string, object?> Constraints { get; init; }
        = new Dictionary<string, object?>();

    public abstract string PatternType { get; }
}
