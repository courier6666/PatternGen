using PatternGen.Core.Generation.Ast;
using PatternGen.Core.Generation.Evaluator;
using PatternGen.Core.Generation.Parser;

namespace PatternGen.Core.Tests;

public class TemplateEvaluatorTests
{
    private static readonly TemplateParser Parser = new();

    private static string Render(string template, Dictionary<string, object?> root,
        IReadOnlyDictionary<string, TemplateTree>? partials = null)
    {
        var tree = Parser.Parse(template);
        var ctx = new TemplateContext(root);
        var resolver = partials is null
            ? DictionaryNestedTemplateResolver.Empty
            : new DictionaryNestedTemplateResolver(partials);
        return new TemplateEvaluator(resolver).Evaluate(tree, ctx);
    }

    [Fact]
    public void Text_block_is_emitted_verbatim()
    {
        Assert.Equal("hello", Render("hello", new Dictionary<string, object?>()));
    }

    [Fact]
    public void Placeholder_resolves_dotted_path()
    {
        var root = new Dictionary<string, object?>
        {
            ["roles"] = new Dictionary<string, object?> { ["subject"] = "Order" }
        };

        Assert.Equal("class Order", Render("class {{roles.subject}}", root));
    }

    [Fact]
    public void Missing_placeholder_emits_empty_string()
    {
        Assert.Equal("x=", Render("x={{nope}}", new Dictionary<string, object?>()));
    }

    [Fact]
    public void If_block_emits_body_when_truthy()
    {
        var root = new Dictionary<string, object?> { ["flag"] = true };

        Assert.Equal("yes", Render("{{#if flag}}yes{{/if}}", root));
    }

    [Fact]
    public void If_block_omits_body_when_falsy()
    {
        var root = new Dictionary<string, object?> { ["flag"] = false };

        Assert.Equal("", Render("{{#if flag}}yes{{/if}}", root));
    }

    [Fact]
    public void If_block_treats_empty_collection_as_falsy()
    {
        var root = new Dictionary<string, object?> { ["xs"] = new List<object?>() };

        Assert.Equal("", Render("{{#if xs}}any{{/if}}", root));
    }

    [Fact]
    public void Loop_iterates_over_collection_and_binds_this()
    {
        var root = new Dictionary<string, object?>
        {
            ["xs"] = new List<object?> { "a", "b", "c" }
        };

        Assert.Equal("a;b;c;", Render("{{#each xs}}{{this}};{{/each}}", root));
    }

    [Fact]
    public void Loop_over_missing_path_renders_empty()
    {
        Assert.Equal("", Render("{{#each nope}}x{{/each}}", new Dictionary<string, object?>()));
    }

    [Fact]
    public void Loop_binds_dictionary_items_as_scope_for_this_dotted_paths()
    {
        var root = new Dictionary<string, object?>
        {
            ["xs"] = new List<object?>
            {
                new Dictionary<string, object?> { ["name"] = "A" },
                new Dictionary<string, object?> { ["name"] = "B" }
            }
        };

        Assert.Equal("A,B,", Render("{{#each xs}}{{this.name}},{{/each}}", root));
    }

    [Fact]
    public void Nested_template_is_rendered_with_outer_context()
    {
        var partialTree = new TemplateParser().Parse("[{{roles.subject}}]");
        var partials = new Dictionary<string, TemplateTree> { ["body"] = partialTree };
        var root = new Dictionary<string, object?>
        {
            ["roles"] = new Dictionary<string, object?> { ["subject"] = "Order" }
        };

        Assert.Equal("start [Order] end", Render("start {{> body}} end", root, partials));
    }

    [Fact]
    public void Nested_template_inside_loop_sees_this()
    {
        var partialTree = new TemplateParser().Parse("<{{this}}>");
        var partials = new Dictionary<string, TemplateTree> { ["item"] = partialTree };
        var root = new Dictionary<string, object?>
        {
            ["xs"] = new List<object?> { "a", "b" }
        };

        Assert.Equal("<a><b>", Render("{{#each xs}}{{> item}}{{/each}}", root, partials));
    }

    [Fact]
    public void Unknown_partial_throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            Render("{{> missing}}", new Dictionary<string, object?>()));
    }

    [Fact]
    public void Boolean_placeholder_formats_lowercase()
    {
        var root = new Dictionary<string, object?> { ["b"] = true };

        Assert.Equal("x=true", Render("x={{b}}", root));
    }

    [Fact]
    public void Top_level_evaluate_returns_single_string_per_template()
    {
        var tree = Parser.Parse("line1\nline2");
        var ctx = new TemplateContext(new Dictionary<string, object?>());

        var output = new TemplateEvaluator().Evaluate(tree, ctx);

        Assert.Equal("line1\nline2", output);
    }

    [Fact]
    public void Standalone_each_strips_tag_lines_but_keeps_body_lines()
    {
        var template =
            "using System;\n" +
            "{{#each usings}}using {{this}};\n" +
            "{{/each}}" +
            "class X {}\n";
        var root = new Dictionary<string, object?>
        {
            ["usings"] = new List<object?> { "A", "B" }
        };

        var output = Render(template, root);

        Assert.Equal(
            "using System;\n" +
            "using A;\n" +
            "using B;\n" +
            "class X {}\n",
            output);
    }
}
