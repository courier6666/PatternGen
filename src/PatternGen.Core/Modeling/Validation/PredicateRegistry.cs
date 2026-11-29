namespace PatternGen.Core.Modeling.Validation;

public sealed class PredicateRegistry
{
    private readonly Dictionary<string, IPredicate> _predicates
        = new(StringComparer.OrdinalIgnoreCase);

    public PredicateRegistry Register(IPredicate predicate)
    {
        _predicates[predicate.Name] = predicate;
        return this;
    }

    public bool TryGet(string name, out IPredicate predicate)
        => _predicates.TryGetValue(name, out predicate!);

    public IReadOnlyCollection<string> Names => _predicates.Keys;
}
