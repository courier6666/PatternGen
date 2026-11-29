namespace PatternGen.Core.Modeling.Validation.Predicates;

public sealed class HasFieldPredicate : IPredicate
{
    public string Name => "HasField";

    public bool Evaluate(PredicateContext ctx, IReadOnlyList<object?> args)
    {
        if (args.Count != 2) return false;
        var entity = ctx.ResolveEntityName(args[0]);
        var field = args[1] as string;
        if (entity is null || field is null) return false;
        return ctx.Model.TryGetEntity(entity, out var e)
            && e.Properties.Any(p => string.Equals(p.Name, field, StringComparison.Ordinal));
    }
}
