using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Patterns.Observer;

namespace PatternGen.Core.Tests;

public class ObserverPatternTests
{
    private static PatternSpec ValidSpec() => new()
    {
        Pattern = "Observer",
        Target = "Order",
        Roles = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["subject"] = "Order",
            ["observer"] = "IObserver",
            ["concreteObservers"] = new List<object?> { "LoggerObserver" }
        },
        Options = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["notifyMethod"] = "Notify",
            ["collectionType"] = "List"
        },
        Constraints = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["mustHaveSubscribe"] = true,
            ["mustHaveUnsubscribe"] = true
        }
    };

    [Fact]
    public void Parser_builds_observer_model_from_valid_spec()
    {
        var result = new ObserverPatternParser().Parse(ValidSpec());

        Assert.True(result.Success);
        var model = Assert.IsType<ObserverPatternModel>(result.Model);
        Assert.Equal("Order", model.Subject);
        Assert.Equal("IObserver", model.Observer);
        Assert.Equal("Notify", model.NotifyMethod);
        Assert.Equal(new[] { "LoggerObserver" }, model.ConcreteObservers);
        Assert.True(model.MustHaveSubscribe);
    }

    [Fact]
    public void Parser_populates_dicts_with_defaults_applied()
    {
        var minimal = new PatternSpec
        {
            Pattern = "Observer",
            Target = "Order",
            Roles = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["subject"] = "Order",
                ["observer"] = "IObserver"
            }
        };

        var result = new ObserverPatternParser().Parse(minimal);

        Assert.True(result.Success);
        var model = Assert.IsType<ObserverPatternModel>(result.Model);
        Assert.Equal("Notify", model.Options["notifyMethod"]);
        Assert.Equal("List", model.Options["collectionType"]);
        Assert.Equal(true, model.Constraints["mustHaveSubscribe"]);
        Assert.Equal(true, model.Constraints["mustHaveUnsubscribe"]);
    }

    [Fact]
    public void Parser_rejects_unknown_role_with_PG0007()
    {
        var spec = ValidSpec() with
        {
            Roles = new Dictionary<string, object?>(ValidSpec().Roles) { ["bogus"] = "x" }
        };

        var result = new ObserverPatternParser().Parse(spec);

        Assert.False(result.Success);
        Assert.Contains(result.Diagnostics.Diagnostics, d => d.Id == "PG0007");
    }

    [Fact]
    public void Parser_rejects_wrong_role_type_with_PG0008()
    {
        var spec = ValidSpec() with
        {
            Roles = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["subject"] = 42L,
                ["observer"] = "IObserver"
            }
        };

        var result = new ObserverPatternParser().Parse(spec);

        Assert.False(result.Success);
        Assert.Contains(result.Diagnostics.Diagnostics, d => d.Id == "PG0008");
    }

    [Fact]
    public void Parser_rejects_missing_required_role_with_PG0009()
    {
        var spec = ValidSpec() with
        {
            Roles = new Dictionary<string, object?>(StringComparer.Ordinal) { ["observer"] = "IObserver" }
        };

        var result = new ObserverPatternParser().Parse(spec);

        Assert.False(result.Success);
        Assert.Contains(result.Diagnostics.Diagnostics, d => d.Id == "PG0009");
    }

    [Fact]
    public void Parser_rejects_non_bool_constraint_with_PG0008()
    {
        var spec = ValidSpec() with
        {
            Constraints = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["mustHaveSubscribe"] = "yes"
            }
        };

        var result = new ObserverPatternParser().Parse(spec);

        Assert.False(result.Success);
        Assert.Contains(result.Diagnostics.Diagnostics, d => d.Id == "PG0008");
    }
}
