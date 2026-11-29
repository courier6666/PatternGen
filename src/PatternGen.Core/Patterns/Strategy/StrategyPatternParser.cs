using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns.Strategy;

public sealed class StrategyPatternParser : IPatternModelParser
{
    private const string Pattern = StrategyPatternModel.TypeName;

    private static readonly HashSet<string> AllowedRoles = new(StringComparer.Ordinal)
        { "context", "strategy", "concreteStrategies" };

    private static readonly HashSet<string> AllowedOptions = new(StringComparer.Ordinal)
        { "strategyProperty", "strategyMethod", "strategyReturnType", "strategyParameters" };

    private static readonly HashSet<string> AllowedConstraints = new(StringComparer.Ordinal)
        { "mustHaveSetter", "contextMustExist" };

    public string PatternType => Pattern;

    public PatternParseResult Parse(PatternSpec spec)
    {
        var diagnostics = new ValidationResult();

        PatternSpecReader.CheckAllowedKeys(spec.Roles, AllowedRoles, "role", Pattern, diagnostics);
        PatternSpecReader.CheckAllowedKeys(spec.Options, AllowedOptions, "option", Pattern, diagnostics);
        PatternSpecReader.CheckAllowedKeys(spec.Constraints, AllowedConstraints, "constraint", Pattern, diagnostics);

        var context = PatternSpecReader.ReadRequiredString(spec.Roles, "context", "role", Pattern, diagnostics);
        var strategy = PatternSpecReader.ReadRequiredString(spec.Roles, "strategy", "role", Pattern, diagnostics);
        var concreteStrategies = PatternSpecReader.ReadStringList(spec.Roles, "concreteStrategies", "role", diagnostics);
        var strategyProperty = PatternSpecReader.ReadString(spec.Options, "strategyProperty", "option", diagnostics) ?? "Strategy";
        var strategyMethod = PatternSpecReader.ReadString(spec.Options, "strategyMethod", "option", diagnostics) ?? "Execute";
        var returnType = PatternSpecReader.ReadString(spec.Options, "strategyReturnType", "option", diagnostics) ?? "void";
        var parameterSpecs = PatternSpecReader.ReadStringList(spec.Options, "strategyParameters", "option", diagnostics);
        var mustHaveSetter = PatternSpecReader.ReadBool(spec.Constraints, "mustHaveSetter", "constraint", diagnostics) ?? true;
        var contextMustExist = PatternSpecReader.ReadBool(spec.Constraints, "contextMustExist", "constraint", diagnostics) ?? false;

        var parameters = ParseParameters(parameterSpecs, diagnostics);

        if (diagnostics.HasErrors)
            return PatternParseResult.Fail(diagnostics);

        return PatternParseResult.Ok(new StrategyPatternModel
        {
            Target = string.IsNullOrEmpty(spec.Target) ? context! : spec.Target,
            Usings = spec.Usings,
            Roles = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["context"] = context,
                ["strategy"] = strategy,
                ["concreteStrategies"] = concreteStrategies.Cast<object?>().ToList()
            },
            Options = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["strategyProperty"] = strategyProperty,
                ["strategyMethod"] = strategyMethod,
                ["strategyReturnType"] = returnType,
                ["strategyParameters"] = parameterSpecs.Cast<object?>().ToList(),
                // Derived for the templates.
                ["isVoid"] = returnType == "void",
                ["parameters"] = parameters
            },
            Constraints = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["mustHaveSetter"] = mustHaveSetter,
                ["contextMustExist"] = contextMustExist
            }
        });
    }

    /// <summary>"decimal amount" → { type: "decimal", name: "amount" }.</summary>
    private static List<object?> ParseParameters(IReadOnlyList<string> specs, ValidationResult diagnostics)
    {
        var list = new List<object?>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var raw in specs)
        {
            var text = raw.Trim();
            var split = text.LastIndexOfAny(new[] { ' ', '\t' });
            var type = split > 0 ? text.Substring(0, split).Trim() : string.Empty;
            var name = split > 0 ? text.Substring(split + 1) : text;

            if (!CSharpNames.IsTypeExpression(type) || !CSharpNames.IsIdentifier(name))
            {
                diagnostics.Add(PgDiagnostic.Error(
                    PgErrorCode.InvalidOptionValue,
                    $"Strategy: strategyParameters entry '{raw}' must be '<type> <name>', e.g. 'decimal amount'."));
                continue;
            }
            if (!names.Add(name))
            {
                diagnostics.Add(PgDiagnostic.Error(
                    PgErrorCode.InvalidOptionValue,
                    $"Strategy: parameter name '{name}' appears more than once in strategyParameters."));
                continue;
            }
            list.Add(new Dictionary<string, object?>(StringComparer.Ordinal) { ["type"] = type, ["name"] = name });
        }
        return list;
    }
}
