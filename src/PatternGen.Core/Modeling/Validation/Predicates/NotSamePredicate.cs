namespace PatternGen.Core.Modeling.Validation.Predicates;

public sealed class NotSamePredicate : IPredicate
{
    public string Name => "NotSame";

    public bool Evaluate(PredicateContext ctx, IReadOnlyList<object?> args)
    {
        if (args.Count != 2) return false;
        var a = ctx.ResolveEntityName(args[0]);
        var b = ctx.ResolveEntityName(args[1]);
        return a is not null && b is not null && !string.Equals(a, b, StringComparison.Ordinal);
    }
}
