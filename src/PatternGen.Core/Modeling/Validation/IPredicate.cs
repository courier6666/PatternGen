namespace PatternGen.Core.Modeling.Validation;

public interface IPredicate
{
    string Name { get; }

    bool Evaluate(PredicateContext ctx, IReadOnlyList<object?> args);
}
