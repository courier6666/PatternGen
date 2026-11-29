using PatternGen.Core.Catalog;

namespace PatternGen.Core.Modeling.Validation;

public sealed class SpecificationRunner
{
    private readonly PredicateRegistry _predicates;

    public SpecificationRunner(PredicateRegistry predicates)
    {
        _predicates = predicates;
    }

    public ValidationResult Run(
        IReadOnlyList<SpecificationCheck> specification,
        PredicateContext context,
        string patternType)
    {
        var result = new ValidationResult();

        foreach (var check in specification)
        {
            if (!_predicates.TryGet(check.Name, out var predicate))
            {
                result.Add(PgDiagnostic.Error(
                    PgErrorCode.PredicateFailed,
                    $"Pattern '{patternType}' references unknown predicate '{check.Name}'."));
                continue;
            }

            var args = check.Args.Cast<object?>().ToList();
            if (!predicate.Evaluate(context, args))
            {
                result.Add(PgDiagnostic.Error(
                    PgErrorCode.PredicateFailed,
                    $"Pattern '{patternType}' specification check failed: {check.Name}({string.Join(", ", check.Args)})."));
            }
        }

        return result;
    }

    /// <summary>
    /// Constraints as predicates: each enabled constraint (truthy value) must satisfy the checks the pattern
    /// manifest declares for it in <c>constraintChecks</c>.
    /// </summary>
    public ValidationResult RunConstraintChecks(
        IReadOnlyDictionary<string, IReadOnlyList<SpecificationCheck>> constraintChecks,
        IReadOnlyDictionary<string, object?> constraints,
        PredicateContext context,
        string patternType)
    {
        var result = new ValidationResult();

        foreach (var (constraint, checks) in constraintChecks)
        {
            if (!constraints.TryGetValue(constraint, out var value) || value is not true)
                continue;

            foreach (var check in checks)
            {
                if (!_predicates.TryGet(check.Name, out var predicate))
                {
                    result.Add(PgDiagnostic.Error(
                        PgErrorCode.PredicateFailed,
                        $"Pattern '{patternType}' constraint '{constraint}' references unknown predicate '{check.Name}'."));
                    continue;
                }

                if (!predicate.Evaluate(context, check.Args.Cast<object?>().ToList()))
                {
                    var args = check.Args.Select(a => context.ResolveEntityName(a) is { } n && n != a ? $"{a}={n}" : a);
                    result.Add(PgDiagnostic.Error(
                        PgErrorCode.ConstraintFailed,
                        $"Pattern '{patternType}' constraint '{constraint}' is not satisfied: {check.Name}({string.Join(", ", args)})."));
                }
            }
        }

        return result;
    }
}
