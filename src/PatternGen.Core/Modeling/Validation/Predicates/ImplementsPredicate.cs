namespace PatternGen.Core.Modeling.Validation.Predicates;

public sealed class ImplementsPredicate : IPredicate
{
    public string Name => "Implements";

    public bool Evaluate(PredicateContext ctx, IReadOnlyList<object?> args)
    {
        if (args.Count != 2) return false;
        var entity = ctx.ResolveEntityName(args[0]);
        var iface = ctx.ResolveEntityName(args[1]);
        if (entity is null || iface is null) return false;
        return ctx.Model.TryGetEntity(entity, out var e)
            && e.Interfaces.Any(i => string.Equals(i, iface, StringComparison.Ordinal));
    }
}
