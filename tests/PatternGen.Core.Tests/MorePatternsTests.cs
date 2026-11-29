using PatternGen.Contracts;
using PatternGen.Core.Catalog;
using PatternGen.Core.Generation.Context;
using PatternGen.Core.Generation.Output;
using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Patterns.Builder;
using PatternGen.Core.Patterns.Composite;
using PatternGen.Core.Patterns.FactoryMethod;
using PatternGen.Core.Patterns.Strategy;

namespace PatternGen.Core.Tests;

public class MorePatternsTests
{
    private static readonly FileSystemTemplateCatalog Catalog = new(TemplatesRoot.Path("templates"));
    private static readonly TemplateContextFactory ContextFactory = new();

    private static IReadOnlyList<GeneratedFile> RenderAll(string patternType, IPatternModelParser parser, PatternSpec spec, ModelRoot model)
    {
        Assert.True(Catalog.TryGet(patternType, out var manifest));
        var parsed = parser.Parse(spec);
        Assert.True(parsed.Success, string.Join("; ", parsed.Diagnostics.Diagnostics.Select(d => d.Message)));
        var context = ContextFactory.Build(parsed.Model!, model);
        return new PatternFileGenerator().Generate(manifest, context);
    }

    /// <summary>The regenerated (non-scaffold) files by path.</summary>
    private static Dictionary<string, string> Render(string patternType, IPatternModelParser parser, PatternSpec spec, ModelRoot model)
        => RenderAll(patternType, parser, spec, model).Where(f => !f.Scaffold).ToDictionary(f => f.RelativePath, f => f.Content);

    private static Dictionary<string, object?> Dict(params (string Key, object? Value)[] items)
        => items.ToDictionary(i => i.Key, i => i.Value, StringComparer.Ordinal);

    [Fact]
    public void Catalog_discovers_all_patterns()
    {
        var types = Catalog.GetPatternTypes();
        Assert.Contains("Observer", types);
        Assert.Contains("FactoryMethod", types);
        Assert.Contains("Strategy", types);
        Assert.Contains("Builder", types);
        Assert.Contains("Composite", types);
        Assert.Contains("Entity", types);
    }

    [Fact]
    public void FactoryMethod_generates_creator_and_product()
    {
        var spec = new PatternSpec
        {
            Pattern = "FactoryMethod",
            Target = "DocumentCreator",
            Roles = Dict(("creator", "DocumentCreator"), ("product", "IDocument"), ("concreteCreators", new List<object?> { "PdfCreator", "WordCreator" })),
            Options = Dict(("factoryMethod", "CreateDocument"))
        };

        var files = Render("FactoryMethod", new FactoryMethodPatternParser(), spec, new ModelRoot());

        Assert.Equal(2, files.Count);
        Assert.Contains("public abstract partial class DocumentCreator", files["DocumentCreator.cs"]);
        Assert.Contains("public abstract IDocument CreateDocument()", files["DocumentCreator.cs"]);
        Assert.Contains("public interface IDocument", files["IDocument.cs"]);
    }

    [Fact]
    public void FactoryMethod_scaffolds_one_concrete_creator_per_role_entry()
    {
        var spec = new PatternSpec
        {
            Pattern = "FactoryMethod",
            Roles = Dict(("creator", "DocumentCreator"), ("product", "IDocument"), ("concreteCreators", new List<object?> { "PdfCreator", "WordCreator" })),
            Options = Dict(("factoryMethod", "CreateDocument"))
        };

        var scaffolds = RenderAll("FactoryMethod", new FactoryMethodPatternParser(), spec, new ModelRoot()).Where(f => f.Scaffold).ToList();

        Assert.Equal(new[] { "PdfCreator.cs", "WordCreator.cs" }, scaffolds.Select(f => f.RelativePath));
        Assert.All(scaffolds, f => Assert.Equal("FactoryMethod", f.Pattern));
        Assert.Contains("public class PdfCreator : DocumentCreator", scaffolds[0].Content);
        Assert.Contains("public override IDocument CreateDocument()", scaffolds[0].Content);
    }

    [Fact]
    public void FactoryMethod_product_interface_gets_members_from_the_product_entity()
    {
        var model = new ModelRoot
        {
            Entities = new[]
            {
                new Entity
                {
                    Name = "IDocument",
                    Type = EntityKind.Interface,
                    Properties = new[] { new PropertyDef { Name = "Title", Type = "string" } },
                    Methods = new[]
                    {
                        new MethodDef { Name = "Render", ReturnType = "string", Params = new[] { new ParamDef { Name = "width", Type = "int" } } }
                    }
                }
            }
        };
        var spec = new PatternSpec
        {
            Pattern = "FactoryMethod",
            Roles = Dict(("creator", "DocumentCreator"), ("product", "IDocument"))
        };

        var product = Render("FactoryMethod", new FactoryMethodPatternParser(), spec, model)["IDocument.cs"];

        Assert.Contains("    string Title { get; }", product);
        Assert.Contains("    string Render(int width);", product);
    }

    [Fact]
    public void Strategy_generates_context_partial_and_strategy_interface()
    {
        var spec = new PatternSpec
        {
            Pattern = "Strategy",
            Target = "Sorter",
            Roles = Dict(("context", "Sorter"), ("strategy", "ISortStrategy"), ("concreteStrategies", new List<object?> { "QuickSort", "MergeSort" })),
            Options = Dict(("strategyProperty", "Algorithm"), ("strategyMethod", "Sort")),
            Constraints = Dict(("mustHaveSetter", true))
        };

        var files = Render("Strategy", new StrategyPatternParser(), spec, new ModelRoot());

        Assert.Equal(2, files.Count);
        Assert.Contains("private ISortStrategy _algorithm;", files["Sorter.Strategy.cs"]);
        Assert.Contains("public void SetAlgorithm(ISortStrategy strategy) => _algorithm = strategy;", files["Sorter.Strategy.cs"]);
        Assert.Contains("public void RunSort()", files["Sorter.Strategy.cs"]);
        Assert.Contains("=> _algorithm?.Sort();", files["Sorter.Strategy.cs"]);
        Assert.Contains("void Sort();", files["ISortStrategy.cs"]);
    }

    [Fact]
    public void Strategy_with_return_type_and_parameters_passes_them_through()
    {
        var spec = new PatternSpec
        {
            Pattern = "Strategy",
            Roles = Dict(("context", "Checkout"), ("strategy", "ITaxStrategy"), ("concreteStrategies", new List<object?> { "FlatTax" })),
            Options = Dict(
                ("strategyProperty", "Tax"),
                ("strategyMethod", "Calculate"),
                ("strategyReturnType", "decimal"),
                ("strategyParameters", new List<object?> { "decimal amount", "string region" }))
        };

        var all = RenderAll("Strategy", new StrategyPatternParser(), spec, new ModelRoot());
        var files = all.ToDictionary(f => f.RelativePath, f => f.Content);

        Assert.Contains("decimal Calculate(decimal amount, string region);", files["ITaxStrategy.cs"]);
        Assert.Contains("public decimal RunCalculate(decimal amount, string region)", files["Checkout.Strategy.cs"]);
        Assert.Contains(".Calculate(amount, region);", files["Checkout.Strategy.cs"]);
        Assert.Contains("throw new System.InvalidOperationException(\"No ITaxStrategy has been set.\")", files["Checkout.Strategy.cs"]);
        Assert.Contains("public decimal Calculate(decimal amount, string region)", files["FlatTax.cs"]);
    }

    [Theory]
    [InlineData("decimal")]
    [InlineData("amount")]
    [InlineData("decimal class")]
    public void Strategy_rejects_malformed_parameters(string parameter)
    {
        var spec = new PatternSpec
        {
            Pattern = "Strategy",
            Roles = Dict(("context", "Checkout"), ("strategy", "ITaxStrategy")),
            Options = Dict(("strategyParameters", new List<object?> { parameter }))
        };

        var parsed = new StrategyPatternParser().Parse(spec);

        Assert.False(parsed.Success);
        Assert.Contains(parsed.Diagnostics.Diagnostics, d => d.Id == "PG0014");
    }

    [Fact]
    public void Strategy_without_setter_omits_setter_method()
    {
        var spec = new PatternSpec
        {
            Pattern = "Strategy",
            Target = "Sorter",
            Roles = Dict(("context", "Sorter"), ("strategy", "ISortStrategy")),
            Constraints = Dict(("mustHaveSetter", false))
        };

        var files = Render("Strategy", new StrategyPatternParser(), spec, new ModelRoot());

        Assert.DoesNotContain("SetStrategy", files["Sorter.Strategy.cs"]);
    }

    [Fact]
    public void Builder_generates_builder_class_with_default_method_name_and_fresh_products()
    {
        var spec = new PatternSpec
        {
            Pattern = "Builder",
            Target = "House",
            Roles = Dict(("product", "House"), ("builder", "HouseBuilder"))
        };

        var files = Render("Builder", new BuilderPatternParser(), spec, new ModelRoot());

        var builder = Assert.Single(files).Value;
        Assert.Contains("public partial class HouseBuilder", builder);
        Assert.Contains("public House Build()", builder);
        Assert.Contains("_product = new();", builder);
        Assert.DoesNotContain("With", builder);
    }

    [Fact]
    public void Builder_generates_with_methods_from_product_properties_when_asked()
    {
        var model = new ModelRoot
        {
            Entities = new[]
            {
                new Entity
                {
                    Name = "House",
                    Properties = new[]
                    {
                        new PropertyDef { Name = "Floors", Type = "int" },
                        new PropertyDef { Name = "roof", Type = "string" }
                    }
                }
            }
        };
        var spec = new PatternSpec
        {
            Pattern = "Builder",
            Roles = Dict(("product", "House"), ("builder", "HouseBuilder")),
            Options = Dict(("generateWithMethods", true))
        };

        var builder = Render("Builder", new BuilderPatternParser(), spec, model)["HouseBuilder.cs"];

        Assert.Contains("public HouseBuilder WithFloors(int value)", builder);
        Assert.Contains("_product.Floors = value;", builder);
        Assert.Contains("public HouseBuilder WithRoof(string value)", builder);
        Assert.Contains("_product.roof = value;", builder);
    }

    [Fact]
    public void Composite_generates_component_interface_composite_class_and_leaf_scaffold()
    {
        var spec = new PatternSpec
        {
            Pattern = "Composite",
            Target = "IFileSystemNode",
            Roles = Dict(("component", "IFileSystemNode"), ("leaf", "FileNode"), ("composite", "DirectoryNode")),
            Options = Dict(("operationMethod", "Print"), ("collectionType", "List"))
        };

        var all = RenderAll("Composite", new CompositePatternParser(), spec, new ModelRoot());
        var files = all.Where(f => !f.Scaffold).ToDictionary(f => f.RelativePath, f => f.Content);

        Assert.Equal(2, files.Count);
        Assert.Contains("public interface IFileSystemNode", files["IFileSystemNode.cs"]);
        Assert.Contains("using System.Collections.Generic;", files["DirectoryNode.cs"]);
        Assert.Contains("public partial class DirectoryNode : IFileSystemNode", files["DirectoryNode.cs"]);
        Assert.Contains("private readonly List<IFileSystemNode> _children", files["DirectoryNode.cs"]);
        Assert.Contains("public System.Collections.Generic.IEnumerable<IFileSystemNode> Children => _children;", files["DirectoryNode.cs"]);
        Assert.Contains("public void Print()", files["DirectoryNode.cs"]);

        var leaf = Assert.Single(all, f => f.Scaffold);
        Assert.Equal("FileNode.cs", leaf.RelativePath);
        Assert.Contains("public class FileNode : IFileSystemNode", leaf.Content);
    }

    [Fact]
    public void Collection_type_using_is_added_when_missing()
    {
        var spec = new PatternSpec
        {
            Pattern = "Composite",
            Roles = Dict(("component", "IPart"), ("leaf", "Bolt"), ("composite", "Kit")),
            Options = Dict(("collectionType", "ObservableCollection"))
        };

        var files = Render("Composite", new CompositePatternParser(), spec, new ModelRoot());

        Assert.Contains("using System.Collections.ObjectModel;", files["Kit.cs"]);
    }

    [Fact]
    public void Namespace_is_emitted_when_given()
    {
        var spec = new PatternSpec
        {
            Pattern = "Composite",
            Roles = Dict(("component", "IPart"), ("leaf", "Bolt"), ("composite", "Kit"))
        };
        Assert.True(Catalog.TryGet("Composite", out var manifest));
        var parsed = new CompositePatternParser().Parse(spec);

        var files = new PatternFileGenerator()
            .Generate(manifest, ContextFactory.Build(parsed.Model!, new ModelRoot(), "Shop.Parts"))
            .ToDictionary(f => f.RelativePath, f => f.Content);

        Assert.StartsWith("namespace Shop.Parts;\n\npublic interface IPart", files["IPart.cs"].Replace("\r\n", "\n"));
        Assert.Contains("\n\nnamespace Shop.Parts;\n\npublic partial class Kit", files["Kit.cs"].Replace("\r\n", "\n"));
    }
}
