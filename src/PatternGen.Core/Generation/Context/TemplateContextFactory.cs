using PatternGen.Core.Generation.Evaluator;
using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Parsing;

namespace PatternGen.Core.Generation.Context;

/// <summary>
/// Builds Ctx for one pattern:
/// <list type="bullet">
/// <item><c>target</c>, <c>roles</c>, <c>options</c>, <c>constraints</c>: from the pattern.</item>
/// <item><c>usings</c>: model, pattern and target-entity usings, de-duplicated.</item>
/// <item><c>namespace</c>: where the files go ("" = global namespace).</item>
/// <item><c>entity</c>: the target entity's definition; <c>roleEntities.&lt;role&gt;</c>: the definition of the
/// entity a role names; <c>entities.&lt;Name&gt;</c>: every entity. Absent when the model does not define it.</item>
/// </list>
/// </summary>
public sealed class TemplateContextFactory
{
    public TemplateContext Build(PatternModel pattern, ModelRoot model, string? @namespace = null)
    {
        var entities = model.Entities
            .GroupBy(e => e.Name, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => (object?)EntityView.Create(g.First()), StringComparer.Ordinal);

        entities.TryGetValue(pattern.Target, out var targetEntity);
        var targetUsings = model.Entities.FirstOrDefault(e => e.Name == pattern.Target)?.Usings ?? Array.Empty<string>();

        var usings = new List<object?>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var u in model.Usings.Concat(pattern.Usings).Concat(targetUsings))
            if (seen.Add(u)) usings.Add(u);

        var roleEntities = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (role, value) in pattern.Roles)
            if (value is string name && entities.TryGetValue(name, out var view))
                roleEntities[role] = view;

        var root = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["target"] = pattern.Target,
            ["namespace"] = @namespace ?? string.Empty,
            ["usings"] = usings,
            ["roles"] = pattern.Roles,
            ["options"] = pattern.Options,
            ["constraints"] = pattern.Constraints,
            ["entity"] = targetEntity,
            ["roleEntities"] = roleEntities,
            ["entities"] = entities
        };

        return new TemplateContext(root);
    }
}
