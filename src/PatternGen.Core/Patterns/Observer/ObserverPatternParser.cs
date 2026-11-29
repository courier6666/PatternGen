using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns.Observer;

public sealed class ObserverPatternParser : IPatternModelParser
{
    private const string Pattern = ObserverPatternModel.TypeName;

    private static readonly HashSet<string> AllowedRoles = new(StringComparer.Ordinal)
        { "subject", "observer", "concreteObservers" };

    private static readonly HashSet<string> AllowedOptions = new(StringComparer.Ordinal)
        { "notifyMethod", "collectionType", "typedUpdate" };

    private static readonly HashSet<string> AllowedConstraints = new(StringComparer.Ordinal)
        { "mustHaveSubscribe", "mustHaveUnsubscribe", "subjectMustExist" };

    public string PatternType => Pattern;

    public PatternParseResult Parse(PatternSpec spec)
    {
        var diagnostics = new ValidationResult();

        PatternSpecReader.CheckAllowedKeys(spec.Roles, AllowedRoles, "role", Pattern, diagnostics);
        PatternSpecReader.CheckAllowedKeys(spec.Options, AllowedOptions, "option", Pattern, diagnostics);
        PatternSpecReader.CheckAllowedKeys(spec.Constraints, AllowedConstraints, "constraint", Pattern, diagnostics);

        var subject = PatternSpecReader.ReadRequiredString(spec.Roles, "subject", "role", Pattern, diagnostics);
        var observer = PatternSpecReader.ReadRequiredString(spec.Roles, "observer", "role", Pattern, diagnostics);
        var concrete = PatternSpecReader.ReadStringList(spec.Roles, "concreteObservers", "role", diagnostics);
        var notifyMethod = PatternSpecReader.ReadString(spec.Options, "notifyMethod", "option", diagnostics) ?? "Notify";
        var collectionType = PatternSpecReader.ReadString(spec.Options, "collectionType", "option", diagnostics) ?? "List";
        var mustSubscribe = PatternSpecReader.ReadBool(spec.Constraints, "mustHaveSubscribe", "constraint", diagnostics) ?? true;
        var mustUnsubscribe = PatternSpecReader.ReadBool(spec.Constraints, "mustHaveUnsubscribe", "constraint", diagnostics) ?? true;
        var subjectMustExist = PatternSpecReader.ReadBool(spec.Constraints, "subjectMustExist", "constraint", diagnostics) ?? false;
        var typedUpdate = PatternSpecReader.ReadBool(spec.Options, "typedUpdate", "option", diagnostics) ?? false;

        if (diagnostics.HasErrors)
            return PatternParseResult.Fail(diagnostics);

        var roles = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["subject"] = subject,
            ["observer"] = observer,
            ["concreteObservers"] = concrete.Cast<object?>().ToList()
        };
        var options = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["notifyMethod"] = notifyMethod,
            ["collectionType"] = collectionType,
            ["typedUpdate"] = typedUpdate
        };
        var constraints = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["mustHaveSubscribe"] = mustSubscribe,
            ["mustHaveUnsubscribe"] = mustUnsubscribe,
            ["subjectMustExist"] = subjectMustExist
        };

        return PatternParseResult.Ok(new ObserverPatternModel
        {
            Target = string.IsNullOrEmpty(spec.Target) ? subject! : spec.Target,
            Usings = PatternChecks.WithCollectionUsing(spec.Usings, collectionType),
            Roles = roles,
            Options = options,
            Constraints = constraints
        });
    }
}
