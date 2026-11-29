using PatternGen.Core.Modeling.Model;

namespace PatternGen.Core.Modeling.Validation;

public sealed class ModelContext
{
    public ModelContext(ModelRoot model)
    {
        Model = model;
        EntitiesByName = model.Entities.ToDictionary(e => e.Name, StringComparer.Ordinal);
    }

    public ModelRoot Model { get; }

    public IReadOnlyDictionary<string, Entity> EntitiesByName { get; }

    public bool TryGetEntity(string name, out Entity entity)
        => EntitiesByName.TryGetValue(name, out entity!);
}
