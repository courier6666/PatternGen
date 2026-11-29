using PatternGen.Core.Generation.Context;
using PatternGen.Core.Generation.Evaluator;
using PatternGen.Core.Generation.Parser;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Patterns.Observer;

namespace PatternGen.Core.Tests;

public class TemplateContextFactoryTests
{
    private static (ObserverPatternModel pattern, Modeling.Model.ModelRoot model) BuildObserver()
    {
        var model = new ModelJsonParser().Parse(SampleModels.LoadOrderObserver()).Model!;
        var parse = new ObserverPatternParser().Parse(model.Patterns[0]);
        Assert.True(parse.Success);
        return ((ObserverPatternModel)parse.Model!, model);
    }

    [Fact]
    public void Exposes_target_roles_options_constraints_and_merged_usings()
    {
        var (pattern, model) = BuildObserver();

        var context = new TemplateContextFactory().Build(pattern, model);

        Assert.Equal("Order", context.Resolve("target"));
        Assert.Equal("Order", context.Resolve("roles.subject"));
        Assert.Equal("IObserver", context.Resolve("roles.observer"));
        Assert.Equal("Notify", context.Resolve("options.notifyMethod"));
        Assert.Equal(true, context.Resolve("constraints.mustHaveSubscribe"));

        var usings = context.ResolveEnumerable("usings").Select(u => u?.ToString()).ToList();
        Assert.Contains("System", usings);
        Assert.Contains("System.Collections.Generic", usings);
        Assert.Equal(usings.Distinct().Count(), usings.Count);
    }

    [Fact]
    public void Renders_a_subject_file_end_to_end()
    {
        var (pattern, model) = BuildObserver();
        var context = new TemplateContextFactory().Build(pattern, model);

        var template =
            "{{#each usings}}using {{this}};\n" +
            "{{/each}}" +
            "public partial class {{roles.subject}}\n" +
            "{\n" +
            "    private readonly {{options.collectionType}}<{{roles.observer}}> _observers = new();\n" +
            "{{#if constraints.mustHaveSubscribe}}" +
            "    public void Subscribe({{roles.observer}} o) => _observers.Add(o);\n" +
            "{{/if}}" +
            "    public void {{options.notifyMethod}}() { }\n" +
            "}\n";

        var output = new TemplateEvaluator().Evaluate(
            new TemplateParser().Parse(template), context);

        Assert.Contains("using System;", output);
        Assert.Contains("public partial class Order", output);
        Assert.Contains("private readonly List<IObserver> _observers", output);
        Assert.Contains("public void Subscribe(IObserver o)", output);
        Assert.Contains("public void Notify()", output);
    }
}
