using PatternGen.Contracts;
using PatternGen.Core.Verification;

namespace PatternGen.Core.Tests;

public class RoslynStaticVerifierTests
{
    private static readonly ProjectContext EmptyContext = new()
    {
        ProjectName = "TestProject",
        RootNamespace = "TestProject",
        TargetFramework = "net8.0"
    };

    [Fact]
    public async Task Valid_generated_code_has_no_errors()
    {
        var file = new GeneratedFile
        {
            RelativePath = "Observers/Order.Observable.cs",
            Content =
                "using System.Collections.Generic;\n" +
                "public partial class Order\n" +
                "{\n" +
                "    private readonly List<object> _items = new();\n" +
                "}\n"
        };

        var result = await new RoslynStaticVerifier().VerifyAsync(EmptyContext, new[] { file });

        Assert.False(result.HasErrors);
    }

    [Fact]
    public async Task Unresolved_type_reference_produces_CS0246_with_coordinates()
    {
        var file = new GeneratedFile
        {
            RelativePath = "Services/UsesMyService.cs",
            Content =
                "public class UsesMyService\n" +
                "{\n" +
                "    private readonly MyService _svc;\n" +
                "}\n"
        };

        var result = await new RoslynStaticVerifier().VerifyAsync(EmptyContext, new[] { file });

        Assert.True(result.HasErrors);
        var cs0246 = Assert.Single(result.Diagnostics, d => d.Id == "CS0246");
        Assert.Equal(DiagnosticSeverity.Error, cs0246.Severity);
        Assert.Equal("Services/UsesMyService.cs", cs0246.File);
        Assert.NotNull(cs0246.Line);
        Assert.NotNull(cs0246.Column);
        Assert.True(cs0246.Line > 0);
        Assert.True(cs0246.Column > 0);
    }

    [Fact]
    public async Task Generated_file_can_reference_type_declared_in_project_context()
    {
        var context = EmptyContext with
        {
            SourceFiles = new[]
            {
                new SourceFileDto
                {
                    Path = "Models/Order.cs",
                    Content = "public partial class Order { }"
                }
            }
        };

        var file = new GeneratedFile
        {
            RelativePath = "Models/Order.Partial.cs",
            Content = "public partial class Order { public int Id { get; set; } }"
        };

        var result = await new RoslynStaticVerifier().VerifyAsync(context, new[] { file });

        Assert.False(result.HasErrors);
    }

    [Fact]
    public async Task Full_observer_output_compiles()
    {
        var observer = new GeneratedFile
        {
            RelativePath = "IObserver.cs",
            Content =
                "public interface IObserver\n" +
                "{\n" +
                "    void Update(object subject);\n" +
                "}\n"
        };

        var subject = new GeneratedFile
        {
            RelativePath = "Order.Observable.cs",
            Content =
                "using System.Collections.Generic;\n\n" +
                "public partial class Order\n" +
                "{\n" +
                "    private readonly List<IObserver> _observers = new();\n" +
                "    public void Subscribe(IObserver o) => _observers.Add(o);\n" +
                "    public void Notify() { foreach (var o in _observers) o.Update(this); }\n" +
                "}\n"
        };

        var context = EmptyContext with
        {
            SourceFiles = new[]
            {
                new SourceFileDto
                {
                    Path = "Models/Order.cs",
                    Content = "public partial class Order { }"
                }
            }
        };

        var result = await new RoslynStaticVerifier().VerifyAsync(context, new[] { observer, subject });

        Assert.False(result.HasErrors);
    }

    [Fact]
    public async Task Honors_cancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new RoslynStaticVerifier().VerifyAsync(EmptyContext, Array.Empty<GeneratedFile>(), cts.Token));
    }
}
