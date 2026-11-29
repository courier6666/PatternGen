namespace PatternGen.Core.Modeling.Validation.Predicates;

/// <summary>
/// ExistsInProject(role): the type is already declared in a hand-written source file of the project.
/// Holds when no project context is available (e.g. /api/validate without one), since it cannot be decided.
/// </summary>
public sealed class ExistsInProjectPredicate : IPredicate
{
    public string Name => "ExistsInProject";

    public bool Evaluate(PredicateContext ctx, IReadOnlyList<object?> args)
    {
        if (args.Count != 1) return false;
        var name = ctx.ResolveEntityName(args[0]);
        if (name is null) return false;
        if (ctx.Project is null) return true;
        return ctx.Project.Find(name).Any(t => !t.IsGeneratedByPatternGen);
    }
}
