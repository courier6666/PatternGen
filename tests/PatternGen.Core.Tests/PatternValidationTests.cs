using PatternGen.Core.Catalog;
using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;
using PatternGen.Core.Patterns.Builder;
using PatternGen.Core.Patterns.Composite;
using PatternGen.Core.Patterns.Entity;
using PatternGen.Core.Patterns.Observer;
using PatternGen.Core.Patterns.Strategy;
using PatternGen.Core.Pipeline;
using PatternGen.Core.Projects;

namespace PatternGen.Core.Tests;

/// <summary>Per-pattern validators, constraint checks, discovery and the model schema.</summary>
public class PatternValidationTests
{
    private static Dictionary<string, object?> Dict(params (string Key, object? Value)[] items)
        => items.ToDictionary(i => i.Key, i => i.Value, StringComparer.Ordinal);

    private static ValidationResult Validate(IPatternModelParser parser, IPatternValidator validator, PatternSpec spec, ModelRoot? model = null)
    {
        var parsed = parser.Parse(spec);
        Assert.True(parsed.Success, string.Join("; ", parsed.Diagnostics.Diagnostics.Select(d => d.Message)));
        return validator.Validate(parsed.Model!, new ModelContext(model ?? new ModelRoot()));
    }

    private static PatternSpec Observer(params (string Key, object? Value)[] options) => new()
    {
        Pattern = "Observer",
        Roles = Dict(("subject", "Order"), ("observer", "IOrderObserver"), ("concreteObservers", new List<object?> { "Logger" })),
        Options = Dict(options)
    };

    [Fact]
    public void Valid_observer_passes()
    {
        Assert.Empty(Validate(new ObserverPatternParser(), new ObserverPatternValidator(), Observer(("notifyMethod", "Changed"))).Diagnostics);
    }

    [Theory]
    [InlineData("notify me", "PG0013")]
    [InlineData("class", "PG0013")]
    [InlineData("Subscribe", "PG0014")]
    public void Observer_rejects_bad_notify_method(string name, string code)
    {
        var result = Validate(new ObserverPatternParser(), new ObserverPatternValidator(), Observer(("notifyMethod", name)));

        Assert.Contains(result.Diagnostics, d => d.Id == code);
    }

    [Fact]
    public void Observer_rejects_collections_without_Add()
    {
        var result = Validate(new ObserverPatternParser(), new ObserverPatternValidator(), Observer(("collectionType", "LinkedList")));

        Assert.Contains(result.Diagnostics, d => d.Id == "PG0014" && d.Message.Contains("LinkedList"));
    }

    [Fact]
    public void Observer_rejects_invalid_type_names_and_role_reuse()
    {
        var spec = new PatternSpec
        {
            Pattern = "Observer",
            Roles = Dict(("subject", "Order"), ("observer", "IOrder Observer"), ("concreteObservers", new List<object?> { "Order", "Log", "Log" }))
        };

        var result = Validate(new ObserverPatternParser(), new ObserverPatternValidator(), spec);

        Assert.Contains(result.Diagnostics, d => d.Id == "PG0013" && d.Message.Contains("IOrder Observer"));
        Assert.Contains(result.Diagnostics, d => d.Message.Contains("'Order' in role 'concreteObservers'"));
        Assert.Contains(result.Diagnostics, d => d.Message.Contains("'Log' appears more than once"));
    }

    [Fact]
    public void Strategy_rejects_invalid_return_type_but_accepts_void_and_generics()
    {
        PatternSpec Spec(string returnType) => new()
        {
            Pattern = "Strategy",
            Roles = Dict(("context", "Cart"), ("strategy", "IPricing")),
            Options = Dict(("strategyReturnType", returnType))
        };

        Assert.Empty(Validate(new StrategyPatternParser(), new StrategyPatternValidator(), Spec("void")).Diagnostics);
        Assert.Empty(Validate(new StrategyPatternParser(), new StrategyPatternValidator(), Spec("IReadOnlyList<decimal?>")).Diagnostics);
        Assert.NotEmpty(Validate(new StrategyPatternParser(), new StrategyPatternValidator(), Spec("decimal amount")).Diagnostics);
    }

    [Fact]
    public void Composite_rejects_operation_named_like_a_generated_member()
    {
        var spec = new PatternSpec
        {
            Pattern = "Composite",
            Roles = Dict(("component", "IPart"), ("leaf", "Bolt"), ("composite", "Kit")),
            Options = Dict(("operationMethod", "Add"))
        };

        var result = Validate(new CompositePatternParser(), new CompositePatternValidator(), spec);

        Assert.Contains(result.Diagnostics, d => d.Id == "PG0014");
    }

    [Fact]
    public void Builder_warns_when_with_methods_have_no_properties_to_use()
    {
        var spec = new PatternSpec
        {
            Pattern = "Builder",
            Roles = Dict(("product", "House"), ("builder", "HouseBuilder")),
            Options = Dict(("generateWithMethods", true))
        };

        var result = Validate(new BuilderPatternParser(), new BuilderPatternValidator(), spec);

        Assert.False(result.HasErrors);
        Assert.Contains(result.Diagnostics, d => d.Severity == Contracts.DiagnosticSeverity.Warning);
    }

    [Fact]
    public void Entity_validator_reports_invalid_definitions()
    {
        var model = new ModelRoot
        {
            Entities = new[]
            {
                new Entity
                {
                    Name = "Order",
                    Type = EntityKind.Class,
                    Properties = new[] { new PropertyDef { Name = "Total", Type = "dec imal" } },
                    Methods = new[] { new MethodDef { Name = "Calc", ReturnType = "decimal", Modifiers = new[] { "abstract" } } }
                }
            }
        };

        var result = Validate(new EntityPatternParser(), new EntityPatternValidator(), new PatternSpec { Pattern = "Entity", Target = "Order" }, model);

        Assert.Contains(result.Diagnostics, d => d.Id == "PG0019" && d.Message.Contains("dec imal"));
        Assert.Contains(result.Diagnostics, d => d.Id == "PG0019" && d.Message.Contains("abstract"));
    }

    [Fact]
    public void Entity_requires_a_defined_target_and_a_known_setter()
    {
        var missing = Validate(new EntityPatternParser(), new EntityPatternValidator(), new PatternSpec { Pattern = "Entity", Target = "Nope" });
        var badSetter = new EntityPatternParser().Parse(new PatternSpec { Pattern = "Entity", Target = "X", Options = Dict(("setter", "private")) });

        Assert.Contains(missing.Diagnostics, d => d.Id == "PG0012");
        Assert.Contains(badSetter.Diagnostics.Diagnostics, d => d.Id == "PG0014");
    }

    [Fact]
    public void Constraint_checks_run_only_when_the_constraint_is_on()
    {
        var runner = new SpecificationRunner(StandardPredicates.CreateRegistry());
        var checks = new Dictionary<string, IReadOnlyList<SpecificationCheck>>
        {
            ["subjectMustExist"] = new[] { SpecificationParser.Parse("ExistsInProject(subject)") }
        };
        var roles = Dict(("subject", "Order"));
        var model = new ModelContext(new ModelRoot());
        var emptyProject = ProjectTypeIndex.Build(Array.Empty<(string, string)>());
        var projectWithOrder = ProjectTypeIndex.Build(new[] { ("Order.cs", "public partial class Order { }") });

        var off = runner.RunConstraintChecks(checks, Dict(("subjectMustExist", false)), new PredicateContext(model, roles, emptyProject), "Observer");
        var failing = runner.RunConstraintChecks(checks, Dict(("subjectMustExist", true)), new PredicateContext(model, roles, emptyProject), "Observer");
        var passing = runner.RunConstraintChecks(checks, Dict(("subjectMustExist", true)), new PredicateContext(model, roles, projectWithOrder), "Observer");
        var noProject = runner.RunConstraintChecks(checks, Dict(("subjectMustExist", true)), new PredicateContext(model, roles), "Observer");

        Assert.Empty(off.Diagnostics);
        var error = Assert.Single(failing.Diagnostics);
        Assert.Equal("PG0020", error.Id);
        Assert.Contains("subject=Order", error.Message);
        Assert.Empty(passing.Diagnostics);
        Assert.Empty(noProject.Diagnostics);
    }

    [Fact]
    public void ExistsInProject_ignores_types_only_PatternGen_generated()
    {
        var generatedOnly = ProjectTypeIndex.Build(new[]
        {
            ("Gen.cs", Generation.Output.GeneratedFileHeader.Apply("public partial class Order { }"))
        });
        var ctx = new PredicateContext(new ModelContext(new ModelRoot()), Dict(("subject", "Order")), generatedOnly);

        Assert.False(new Modeling.Validation.Predicates.ExistsInProjectPredicate().Evaluate(ctx, new object?[] { "subject" }));
    }

    [Fact]
    public void Discovery_finds_a_parser_and_validator_for_every_catalog_pattern()
    {
        var catalog = new FileSystemTemplateCatalog(TemplatesRoot.Path("templates"));
        var parsers = PatternComponents.Parsers().Select(p => p.PatternType).ToHashSet();
        var validators = PatternComponents.Validators().Select(v => v.PatternType).ToHashSet();

        foreach (var pattern in catalog.GetPatternTypes())
        {
            Assert.Contains(pattern, parsers);
            Assert.Contains(pattern, validators);
        }
    }

    [Fact]
    public void Model_schema_lists_patterns_and_their_keys()
    {
        var schema = ModelSchemaBuilder.Build(new FileSystemTemplateCatalog(TemplatesRoot.Path("templates")));

        var patternEnum = schema["properties"]!["patterns"]!["items"]!["properties"]!["pattern"]!["enum"]!.AsArray().Select(n => (string)n!);
        Assert.Contains("Observer", patternEnum);
        Assert.Contains("Entity", patternEnum);

        var observer = schema["definitions"]!["pattern.Observer"]!;
        Assert.Equal("boolean", (string)observer["properties"]!["constraints"]!["properties"]!["subjectMustExist"]!["type"]!);
        Assert.Contains("HashSet", observer["properties"]!["options"]!["properties"]!["collectionType"]!["enum"]!.AsArray().Select(n => (string)n!));
        Assert.Equal(new[] { "subject", "observer" }, observer["properties"]!["roles"]!["required"]!.AsArray().Select(n => (string)n!));
        Assert.Equal("#/definitions/stringList", (string)observer["properties"]!["roles"]!["properties"]!["concreteObservers"]!["$ref"]!);
    }
}
