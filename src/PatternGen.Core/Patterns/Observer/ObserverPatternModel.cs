using PatternGen.Core.Modeling.Parsing;

namespace PatternGen.Core.Patterns.Observer;

public sealed record ObserverPatternModel : PatternModel
{
    public const string TypeName = "Observer";

    public override string PatternType => TypeName;

    public string Subject
        => Roles.TryGetValue("subject", out var v) && v is string s ? s : string.Empty;

    public string Observer
        => Roles.TryGetValue("observer", out var v) && v is string s ? s : string.Empty;

    public IReadOnlyList<string> ConcreteObservers
        => Roles.TryGetValue("concreteObservers", out var v) && v is IEnumerable<object?> list
            ? list.OfType<string>().ToArray()
            : Array.Empty<string>();

    public string NotifyMethod
        => Options.TryGetValue("notifyMethod", out var v) && v is string s ? s : "Notify";

    public string CollectionType
        => Options.TryGetValue("collectionType", out var v) && v is string s ? s : "List";

    public bool MustHaveSubscribe
        => !Constraints.TryGetValue("mustHaveSubscribe", out var v) || v is not bool b || b;

    public bool MustHaveUnsubscribe
        => !Constraints.TryGetValue("mustHaveUnsubscribe", out var v) || v is not bool b || b;
}
