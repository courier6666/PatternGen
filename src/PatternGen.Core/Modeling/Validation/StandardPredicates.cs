using PatternGen.Core.Modeling.Validation.Predicates;

namespace PatternGen.Core.Modeling.Validation;

public static class StandardPredicates
{
    public static PredicateRegistry CreateRegistry()
        => new PredicateRegistry()
            .Register(new IsClassPredicate())
            .Register(new IsInterfacePredicate())
            .Register(new HasMethodPredicate())
            .Register(new HasFieldPredicate())
            .Register(new ImplementsPredicate())
            .Register(new NotSamePredicate())
            .Register(new ExistsInProjectPredicate());
}
