using PatternGen.Core.Catalog;
using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Tests;

public class SpecificationRunnerTests
{
    private static readonly SpecificationRunner Runner = new(StandardPredicates.CreateRegistry());

    private static ModelContext ValidContext() => new(new ModelRoot
    {
        Entities = new[]
        {
            new Entity { Name = "Order", Type = EntityKind.Class },
            new Entity { Name = "IObserver", Type = EntityKind.Interface }
        }
    });

    private static PredicateContext ObserverPredCtx(ModelContext model, string subject = "Order", string observer = "IObserver")
        => new(model, new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["subject"] = subject,
            ["observer"] = observer
        });

    private static IReadOnlyList<SpecificationCheck> ObserverSpec() => new[]
    {
        new SpecificationCheck("IsClass", new[] { "subject" }),
        new SpecificationCheck("IsInterface", new[] { "observer" }),
        new SpecificationCheck("NotSame", new[] { "subject", "observer" })
    };

    [Fact]
    public void Accepts_valid_observer_configuration()
    {
        var result = Runner.Run(ObserverSpec(), ObserverPredCtx(ValidContext()), "Observer");

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Reports_PG0011_when_subject_is_not_a_class()
    {
        var ctx = new ModelContext(new ModelRoot
        {
            Entities = new[]
            {
                new Entity { Name = "Order", Type = EntityKind.Interface },
                new Entity { Name = "IObserver", Type = EntityKind.Interface }
            }
        });

        var result = Runner.Run(ObserverSpec(), ObserverPredCtx(ctx), "Observer");

        Assert.False(result.IsValid);
        var diag = Assert.Single(result.Diagnostics, d => d.Id == "PG0011");
        Assert.Contains("IsClass(subject)", diag.Message);
    }

    [Fact]
    public void Reports_PG0011_when_subject_entity_does_not_exist()
    {
        var result = Runner.Run(
            ObserverSpec(),
            ObserverPredCtx(ValidContext(), subject: "DoesNotExist"),
            "Observer");

        Assert.False(result.IsValid);
        Assert.Contains(result.Diagnostics, d => d.Id == "PG0011" && d.Message.Contains("IsClass"));
    }

    [Fact]
    public void Reports_PG0011_when_observer_is_not_an_interface()
    {
        var ctx = new ModelContext(new ModelRoot
        {
            Entities = new[]
            {
                new Entity { Name = "Order", Type = EntityKind.Class },
                new Entity { Name = "IObserver", Type = EntityKind.Class }
            }
        });

        var result = Runner.Run(ObserverSpec(), ObserverPredCtx(ctx), "Observer");

        Assert.False(result.IsValid);
        Assert.Contains(result.Diagnostics, d => d.Id == "PG0011" && d.Message.Contains("IsInterface"));
    }

    [Fact]
    public void Reports_PG0011_when_predicate_is_unknown()
    {
        var result = Runner.Run(
            new[] { new SpecificationCheck("DoesNotExist", new[] { "subject" }) },
            ObserverPredCtx(ValidContext()),
            "Observer");

        Assert.False(result.IsValid);
        var diag = Assert.Single(result.Diagnostics);
        Assert.Equal("PG0011", diag.Id);
        Assert.Contains("unknown predicate", diag.Message);
    }

    [Fact]
    public void Collects_all_failures_in_one_pass()
    {
        var ctx = new ModelContext(new ModelRoot
        {
            Entities = new[]
            {
                new Entity { Name = "Order", Type = EntityKind.Interface },
                new Entity { Name = "IObserver", Type = EntityKind.Class }
            }
        });

        var result = Runner.Run(ObserverSpec(), ObserverPredCtx(ctx), "Observer");

        Assert.Equal(2, result.Diagnostics.Count);
    }
}
