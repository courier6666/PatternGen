using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Parsing;

namespace PatternGen.Core.Tests;

public class ModelJsonParserTests
{
    [Fact]
    public void Parses_sample_order_observer_model()
    {
        var json = SampleModels.LoadOrderObserver();

        var result = new ModelJsonParser().Parse(json);

        Assert.True(result.Success);
        var model = result.Model!;
        Assert.Equal(3, model.Entities.Count);
        Assert.Equal("Order", model.Entities[0].Name);
        Assert.Equal(EntityKind.Class, model.Entities[0].Type);
        Assert.Equal(EntityKind.Interface, model.Entities[1].Type);
        Assert.Single(model.Patterns);

        var pattern = model.Patterns[0];
        Assert.Equal("Observer", pattern.Pattern);
        Assert.Equal("Order", pattern.Roles["subject"]);
        var concrete = Assert.IsType<List<object?>>(pattern.Roles["concreteObservers"]);
        Assert.Equal(2, concrete.Count);
        Assert.Equal(true, pattern.Constraints["mustHaveSubscribe"]);
    }

    [Fact]
    public void Reports_PG0001_for_malformed_json()
    {
        var result = new ModelJsonParser().Parse("not json");

        Assert.False(result.Success);
        var d = Assert.Single(result.Diagnostics.Diagnostics);
        Assert.Equal("PG0001", d.Id);
    }

    [Fact]
    public void Reports_PG0001_when_root_is_not_object()
    {
        var result = new ModelJsonParser().Parse("[]");

        Assert.False(result.Success);
        Assert.Equal("PG0001", result.Diagnostics.Diagnostics[0].Id);
    }

    [Fact]
    public void Entity_type_defaults_to_class_when_missing()
    {
        var result = new ModelJsonParser().Parse("""{"entities":[{"name":"A"}]}""");

        Assert.True(result.Success);
        Assert.Equal(EntityKind.Class, result.Model!.Entities[0].Type);
    }
}
