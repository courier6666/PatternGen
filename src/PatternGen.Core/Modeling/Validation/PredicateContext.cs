using PatternGen.Core.Projects;

namespace PatternGen.Core.Modeling.Validation;

public sealed class PredicateContext
{
    public PredicateContext(
        ModelContext model,
        IReadOnlyDictionary<string, object?> roles,
        ProjectTypeIndex? project = null)
    {
        Model = model;
        Roles = roles;
        Project = project;
    }

    public ModelContext Model { get; }

    public IReadOnlyDictionary<string, object?> Roles { get; }

    /// <summary>Types declared in the user's project, or null when no project context was supplied.</summary>
    public ProjectTypeIndex? Project { get; }

    public string? ResolveEntityName(object? arg)
    {
        if (arg is string s)
        {
            return Roles.TryGetValue(s, out var r) && r is string rs ? rs : s;
        }
        return arg?.ToString();
    }
}
