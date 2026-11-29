namespace PatternGen.Core.Modeling.Validation.Predicates;

public sealed class HasMethodPredicate : IPredicate
{
    public string Name => "HasMethod";

    public bool Evaluate(PredicateContext ctx, IReadOnlyList<object?> args)
    {
        if (args.Count != 2) return false;
        var entity = ctx.ResolveEntityName(args[0]);
        var method = args[1] as string;
        if (entity is null || method is null) return false;
        return ctx.Model.TryGetEntity(entity, out var e)
            && e.Methods.Any(m => string.Equals(m.Name, method, StringComparison.Ordinal));
    }
}
