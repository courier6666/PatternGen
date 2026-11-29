using PatternGen.Contracts;
using PatternGen.Core.Generation.Output;
using PatternGen.Core.Projects;

namespace PatternGen.Core.Tests;

public class OutputReconcilerTests
{
    private static readonly OutputReconciler Reconciler = new();

    private static GeneratedFile Gen(string path, string content, bool scaffold = false, string pattern = "Observer")
        => new() { RelativePath = path, Content = content, Scaffold = scaffold, Pattern = pattern };

    private static SourceFileDto Src(string path, string content) => new() { Path = path, Content = content };

    [Fact]
    public void Identical_files_from_two_patterns_are_merged()
    {
        var result = Reconciler.Reconcile(
            new[] { Gen("IObserver.cs", "public interface IObserver { }"), Gen("IObserver.cs", "public interface IObserver { }") },
            Array.Empty<SourceFileDto>());

        Assert.Single(result.Files);
        Assert.False(result.Diagnostics.HasErrors);
    }

    [Fact]
    public void Different_content_for_one_path_is_PG0015()
    {
        var result = Reconciler.Reconcile(
            new[] { Gen("IObserver.cs", "public interface IObserver { void A(); }"), Gen("IObserver.cs", "public interface IObserver { void B(); }") },
            Array.Empty<SourceFileDto>());

        Assert.Contains(result.Diagnostics.Diagnostics, d => d.Id == "PG0015" && d.Origin == DiagnosticOrigin.Generated);
    }

    [Fact]
    public void Generated_type_that_already_exists_in_the_project_is_PG0016()
    {
        var result = Reconciler.Reconcile(
            new[] { Gen("IObserver.cs", "public interface IObserver { }") },
            new[] { Src("Contracts/IObserver.cs", "public interface IObserver { void Update(object o); }") });

        var error = Assert.Single(result.Diagnostics.Diagnostics);
        Assert.Equal("PG0016", error.Id);
        Assert.Contains("Contracts/IObserver.cs", error.Message);
    }

    [Fact]
    public void Partial_declarations_on_both_sides_are_not_a_conflict()
    {
        var result = Reconciler.Reconcile(
            new[] { Gen("Order.Observable.cs", "public partial class Order { }") },
            new[] { Src("Models/Order.cs", "public partial class Order { }") });

        Assert.False(result.Diagnostics.HasErrors);
    }

    [Fact]
    public void Same_name_in_another_namespace_is_not_a_conflict()
    {
        var result = Reconciler.Reconcile(
            new[] { Gen("IObserver.cs", "namespace App; public interface IObserver { }") },
            new[] { Src("Lib/IObserver.cs", "namespace Lib; public interface IObserver { }") });

        Assert.False(result.Diagnostics.HasErrors);
    }

    [Fact]
    public void Earlier_generated_copy_is_dropped_from_the_project_context()
    {
        var old = GeneratedFileHeader.Apply("public interface IObserver { }");

        var result = Reconciler.Reconcile(
            new[] { Gen("IObserver.cs", "public interface IObserver { void Update(object o); }") },
            new[] { Src("Generated/IObserver.cs", old), Src("Models/Order.cs", "public partial class Order { }") });

        Assert.False(result.Diagnostics.HasErrors);
        Assert.Equal("Models/Order.cs", Assert.Single(result.ProjectSources).Path);
    }

    [Fact]
    public void Hand_written_file_with_the_same_name_is_not_dropped()
    {
        var result = Reconciler.Reconcile(
            new[] { Gen("IObserver.cs", "public interface IObserver { }") },
            new[] { Src("IObserver.cs", "public interface IObserver { }") });

        Assert.Single(result.ProjectSources);
        Assert.Contains(result.Diagnostics.Diagnostics, d => d.Id == "PG0016");
    }

    [Fact]
    public void Scaffold_is_skipped_when_the_type_is_hand_written()
    {
        var result = Reconciler.Reconcile(
            new[] { Gen("PriceAlert.cs", "public class PriceAlert : IStockObserver { }", scaffold: true) },
            new[] { Src("Observers/Alerts.cs", "public sealed class PriceAlert : IStockObserver { }") });

        Assert.Empty(result.Files);
        var info = Assert.Single(result.Diagnostics.Diagnostics);
        Assert.Equal(("PG0017", DiagnosticSeverity.Info), (info.Id, info.Severity));
    }

    [Fact]
    public void Scaffold_is_skipped_when_a_file_of_that_name_exists()
    {
        var result = Reconciler.Reconcile(
            new[] { Gen("Order.Behavior.cs", "public partial class Order { }", scaffold: true) },
            new[] { Src("Models/Order.Behavior.cs", "// the user's file") });

        Assert.Empty(result.Files);
    }

    [Fact]
    public void Scaffold_is_kept_when_only_generated_code_declares_the_type()
    {
        var result = Reconciler.Reconcile(
            new[] { Gen("Order.Behavior.cs", "public partial class Order { }", scaffold: true) },
            new[] { Src("Generated/Order.cs", GeneratedFileHeader.Apply("public partial class Order { }")) });

        Assert.Single(result.Files);
    }

    [Fact]
    public void Header_is_recognised_and_separated_from_the_code()
    {
        var withHeader = GeneratedFileHeader.Apply("\npublic class A { }\n");

        Assert.True(GeneratedFileHeader.IsPresent(withHeader));
        Assert.False(GeneratedFileHeader.IsPresent("// <auto-generated/> by another tool"));
        Assert.EndsWith("</auto-generated>\n\npublic class A { }\n", withHeader);
    }

    [Fact]
    public void Type_index_reads_namespaces_and_partial_modifiers()
    {
        var index = ProjectTypeIndex.Build(new[]
        {
            ("a.cs", "namespace App.Models; public partial class Order { } public interface IThing { }"),
            ("b.cs", "namespace Outer { namespace Inner { public enum Kind { A } } } public delegate void Handler();")
        });

        Assert.True(Assert.Single(index.Find("Order")).IsPartial);
        Assert.Equal("App.Models", index.Find("IThing")[0].Namespace);
        Assert.Equal("Outer.Inner.Kind", Assert.Single(index.Find("Outer.Inner.Kind")).QualifiedName);
        Assert.Empty(index.Find("Wrong.Kind"));
        Assert.True(index.Contains("Handler"));
    }
}
