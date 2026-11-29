using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Validation;
using PatternGen.Core.Modeling.Validation.Predicates;

namespace PatternGen.Core.Tests;

public class PredicateTests
{
    private static ModelContext ContextWith(params Entity[] entities)
        => new(new ModelRoot { Entities = entities });

    private static PredicateContext PredCtx(ModelContext m, Dictionary<string, object?>? roles = null)
        => new(m, roles ?? new Dictionary<string, object?>(StringComparer.Ordinal));

    [Fact]
    public void Registry_lookup_is_case_insensitive()
    {
        var r = StandardPredicates.CreateRegistry();

        Assert.True(r.TryGet("isclass", out _));
        Assert.True(r.TryGet("IsClass", out _));
    }

    [Fact]
    public void IsClass_true_for_class_and_abstract()
    {
        var ctx = ContextWith(
            new Entity { Name = "A", Type = EntityKind.Class },
            new Entity { Name = "B", Type = EntityKind.Abstract },
            new Entity { Name = "I", Type = EntityKind.Interface });
        var p = new IsClassPredicate();

        Assert.True(p.Evaluate(PredCtx(ctx), new object?[] { "A" }));
        Assert.True(p.Evaluate(PredCtx(ctx), new object?[] { "B" }));
        Assert.False(p.Evaluate(PredCtx(ctx), new object?[] { "I" }));
        Assert.False(p.Evaluate(PredCtx(ctx), new object?[] { "Nope" }));
    }

    [Fact]
    public void IsInterface_true_only_for_interface()
    {
        var ctx = ContextWith(
            new Entity { Name = "I", Type = EntityKind.Interface },
            new Entity { Name = "A", Type = EntityKind.Class });
        var p = new IsInterfacePredicate();

        Assert.True(p.Evaluate(PredCtx(ctx), new object?[] { "I" }));
        Assert.False(p.Evaluate(PredCtx(ctx), new object?[] { "A" }));
    }

    [Fact]
    public void HasMethod_and_HasField_work_on_declared_members()
    {
        var ctx = ContextWith(new Entity
        {
            Name = "Order",
            Methods = new[] { new MethodDef { Name = "Save" } },
            Properties = new[] { new PropertyDef { Name = "Id", Type = "int" } }
        });

        Assert.True(new HasMethodPredicate()
            .Evaluate(PredCtx(ctx), new object?[] { "Order", "Save" }));
        Assert.False(new HasMethodPredicate()
            .Evaluate(PredCtx(ctx), new object?[] { "Order", "Nope" }));
        Assert.True(new HasFieldPredicate()
            .Evaluate(PredCtx(ctx), new object?[] { "Order", "Id" }));
    }

    [Fact]
    public void Implements_checks_interfaces_list()
    {
        var ctx = ContextWith(new Entity
        {
            Name = "Order",
            Interfaces = new[] { "IEntity", "IDisposable" }
        });

        Assert.True(new ImplementsPredicate()
            .Evaluate(PredCtx(ctx), new object?[] { "Order", "IEntity" }));
        Assert.False(new ImplementsPredicate()
            .Evaluate(PredCtx(ctx), new object?[] { "Order", "IFoo" }));
    }

    [Fact]
    public void NotSame_distinguishes_resolved_entity_names()
    {
        var ctx = ContextWith(
            new Entity { Name = "A" }, new Entity { Name = "B" });
        var p = new NotSamePredicate();

        Assert.True(p.Evaluate(PredCtx(ctx), new object?[] { "A", "B" }));
        Assert.False(p.Evaluate(PredCtx(ctx), new object?[] { "A", "A" }));
    }

    [Fact]
    public void Predicate_resolves_role_names_when_role_is_in_scope()
    {
        var ctx = ContextWith(new Entity { Name = "Order", Type = EntityKind.Class });
        var roles = new Dictionary<string, object?>(StringComparer.Ordinal) { ["subject"] = "Order" };

        Assert.True(new IsClassPredicate()
            .Evaluate(PredCtx(ctx, roles), new object?[] { "subject" }));
    }
}
