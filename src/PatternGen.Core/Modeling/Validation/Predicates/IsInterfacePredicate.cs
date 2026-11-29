using PatternGen.Core.Modeling.Model;

namespace PatternGen.Core.Modeling.Validation.Predicates;

public sealed class IsInterfacePredicate : IPredicate
{
    public string Name => "IsInterface";

    public bool Evaluate(PredicateContext ctx, IReadOnlyList<object?> args)
    {
        if (args.Count != 1) return false;
        var name = ctx.ResolveEntityName(args[0]);
        return name is not null
            && ctx.Model.TryGetEntity(name, out var e)
            && e.Type == EntityKind.Interface;
    }
}
