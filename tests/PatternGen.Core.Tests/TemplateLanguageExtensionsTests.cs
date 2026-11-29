using PatternGen.Core.Generation.Evaluator;
using PatternGen.Core.Generation.Parser;

namespace PatternGen.Core.Tests;

/// <summary>Helpers, {{#unless}} and loop metadata (@index, @first, @last).</summary>
public class TemplateLanguageExtensionsTests
{
    private static string Render(string template, Dictionary<string, object?> root)
        => new TemplateEvaluator().Evaluate(new TemplateParser().Parse(template), new TemplateContext(root));

    [Theory]
    [InlineData("camel", "Algorithm", "algorithm")]
    [InlineData("pascal", "algorithm", "Algorithm")]
    [InlineData("lower", "MiXed", "mixed")]
    [InlineData("upper", "MiXed", "MIXED")]
    [InlineData("camel", "", "")]
    public void Helper_formats_the_value(string helper, string value, string expected)
    {
        var root = new Dictionary<string, object?> { ["x"] = value };

        Assert.Equal($"[{expected}]", Render($"[{{{{{helper} x}}}}]", root));
    }

    [Fact]
    public void Literal_helper_quotes_strings_and_keeps_numbers()
    {
        var root = new Dictionary<string, object?> { ["s"] = "say \"hi\"\n", ["n"] = 42L, ["b"] = true };

        Assert.Equal("\"say \\\"hi\\\"\\n\" 42 true", Render("{{literal s}} {{literal n}} {{literal b}}", root));
    }

    [Fact]
    public void Unknown_helper_is_a_parse_error()
    {
        var ex = Assert.Throws<TemplateParseException>(() => new TemplateParser().Parse("{{shout x}}"));
        Assert.Contains("Unknown helper 'shout'", ex.Message);
    }

    [Fact]
    public void Unless_renders_when_value_is_falsy()
    {
        var root = new Dictionary<string, object?> { ["on"] = true, ["off"] = false };

        Assert.Equal("B", Render("{{#unless on}}A{{/unless}}{{#unless off}}B{{/unless}}", root));
    }

    [Fact]
    public void Mismatched_unless_closer_is_a_parse_error()
    {
        Assert.Throws<TemplateParseException>(() => new TemplateParser().Parse("{{#unless x}}a{{/if}}"));
    }

    [Fact]
    public void Loop_metadata_supports_separators()
    {
        var root = new Dictionary<string, object?> { ["items"] = new List<object?> { "a", "b", "c" } };

        Assert.Equal("a, b, c", Render("{{#each items}}{{this}}{{#unless @last}}, {{/unless}}{{/each}}", root));
        Assert.Equal("0a1b2c", Render("{{#each items}}{{@index}}{{this}}{{/each}}", root));
        Assert.Equal("[a]bc", Render("{{#each items}}{{#if @first}}[{{this}}]{{/if}}{{#unless @first}}{{this}}{{/unless}}{{/each}}", root));
    }

    [Fact]
    public void Loop_metadata_refers_to_the_innermost_loop()
    {
        var root = new Dictionary<string, object?>
        {
            ["methods"] = new List<object?>
            {
                new Dictionary<string, object?> { ["name"] = "A", ["params"] = new List<object?> { "x", "y" } },
                new Dictionary<string, object?> { ["name"] = "B", ["params"] = new List<object?>() }
            }
        };

        var output = Render(
            "{{#each methods}}{{this.name}}({{#each this.params}}{{this}}{{#unless @last}}, {{/unless}}{{/each}}){{#unless @last}}; {{/unless}}{{/each}}",
            root);

        Assert.Equal("A(x, y); B()", output);
    }

    [Fact]
    public void Loop_metadata_outside_a_loop_is_empty()
    {
        Assert.Equal("[]", Render("[{{@index}}]", new Dictionary<string, object?>()));
    }
}
