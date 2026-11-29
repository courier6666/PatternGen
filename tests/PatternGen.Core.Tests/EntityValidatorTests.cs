using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Tests;

public class EntityValidatorTests
{
    private static ModelRoot ModelWith(params Entity[] entities) => new() { Entities = entities };

    [Fact]
    public void Accepts_valid_model()
    {
        var model = ModelWith(
            new Entity { Name = "Order", Type = EntityKind.Class },
            new Entity { Name = "IObserver", Type = EntityKind.Interface });

        var result = new EntityValidator().Validate(model);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Rejects_invalid_entity_name_with_PG0005()
    {
        var model = ModelWith(new Entity { Name = "1Bad!", Type = EntityKind.Class });

        var result = new EntityValidator().Validate(model);

        Assert.False(result.IsValid);
        Assert.Contains(result.Diagnostics, d => d.Id == "PG0005");
    }

    [Fact]
    public void Rejects_invalid_property_modifier_with_PG0004()
    {
        var model = ModelWith(new Entity
        {
            Name = "Order",
            Properties = new[] { new PropertyDef { Name = "Id", Type = "int", Modifiers = new[] { "weird" } } }
        });

        var result = new EntityValidator().Validate(model);

        Assert.Contains(result.Diagnostics, d => d.Id == "PG0004");
    }

    [Fact]
    public void Method_may_be_async_but_property_may_not()
    {
        var model = ModelWith(new Entity
        {
            Name = "Order",
            Methods = new[] { new MethodDef { Name = "Save", Modifiers = new[] { "public", "async" } } },
            Properties = new[] { new PropertyDef { Name = "Id", Type = "int", Modifiers = new[] { "async" } } }
        });

        var result = new EntityValidator().Validate(model);

        Assert.Contains(result.Diagnostics, d => d.Id == "PG0004" && d.Message.Contains("Id"));
        Assert.DoesNotContain(result.Diagnostics, d => d.Message.Contains("Save"));
    }

    [Fact]
    public void Detects_duplicate_entity_with_PG0006()
    {
        var model = ModelWith(
            new Entity { Name = "Order", Type = EntityKind.Class },
            new Entity { Name = "Order", Type = EntityKind.Class });

        var result = new EntityValidator().Validate(model);

        Assert.Contains(result.Diagnostics, d => d.Id == "PG0006");
    }
}
