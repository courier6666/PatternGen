namespace PatternGen.Core.Catalog;

public sealed record PatternManifest
{
    public string PatternType { get; init; } = string.Empty;

    /// <summary>One-line description, shown in the JSON Schema.</summary>
    public string? Description { get; init; }

    /// <summary>Key → type: "string", "bool", "number", "set&lt;string&gt;" or "enum:A|B|C".</summary>
    public IReadOnlyDictionary<string, string> RoleSchema { get; init; }
        = new Dictionary<string, string>();

    public IReadOnlyDictionary<string, string> OptionSchema { get; init; }
        = new Dictionary<string, string>();

    public IReadOnlyDictionary<string, string> ConstraintSchema { get; init; }
        = new Dictionary<string, string>();

    /// <summary>Roles that must be present.</summary>
    public IReadOnlyList<string> RequiredRoles { get; init; } = Array.Empty<string>();

    public IReadOnlyList<SpecificationCheck> Specification { get; init; }
        = Array.Empty<SpecificationCheck>();

    /// <summary>Constraint key → checks that must hold when the constraint is enabled.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<SpecificationCheck>> ConstraintChecks { get; init; }
        = new Dictionary<string, IReadOnlyList<SpecificationCheck>>();

    public IReadOnlyList<PatternTemplate> Templates { get; init; }
        = Array.Empty<PatternTemplate>();
}
