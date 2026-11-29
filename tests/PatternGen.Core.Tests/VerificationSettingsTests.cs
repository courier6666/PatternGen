using PatternGen.Contracts;
using PatternGen.Core.Verification;

namespace PatternGen.Core.Tests;

/// <summary>The verifier compiles the way the user's project does: framework, nullable, usings, language version.</summary>
public class VerificationSettingsTests
{
    private static readonly RoslynStaticVerifier Verifier = new();

    private static Task<VerificationResult> Verify(ProjectContext context, string projectCode, string? generatedCode = null)
        => Verifier.VerifyAsync(
            context with { SourceFiles = new[] { new SourceFileDto { Path = "Project.cs", Content = projectCode } } },
            generatedCode is null
                ? Array.Empty<GeneratedFile>()
                : new[] { new GeneratedFile { RelativePath = "Gen.cs", Content = generatedCode } });

    [Theory]
    [InlineData("net8.0", ".NETCoreApp", "net8.0")]
    [InlineData(".NETCoreApp,Version=v8.0", ".NETCoreApp", "net8.0")]
    [InlineData("net8.0-windows", ".NETCoreApp", "net8.0")]
    [InlineData("netcoreapp3.1", ".NETCoreApp", "netcoreapp3.1")]
    [InlineData("net472", ".NETFramework", "v4.7.2")]
    [InlineData("net48", ".NETFramework", "v4.8")]
    [InlineData(".NETFramework,Version=v4.7.2", ".NETFramework", "v4.7.2")]
    [InlineData("netstandard2.0", ".NETStandard", "netstandard2.0")]
    public void Target_framework_names_are_parsed(string tfm, string family, string folder)
    {
        var info = TargetFrameworkInfo.Parse(tfm);

        Assert.NotNull(info);
        Assert.Equal((family, folder), (info!.Family, info.Folder));
    }

    [Theory]
    [InlineData("")]
    [InlineData("banana")]
    [InlineData("net")]
    public void Unknown_target_frameworks_are_not_parsed(string tfm)
    {
        Assert.Null(TargetFrameworkInfo.Parse(tfm));
    }

    [Fact]
    public void Net8_reference_assemblies_are_found_and_cached()
    {
        var resolver = new ReferenceAssemblyResolver();

        var first = resolver.Resolve("net8.0", Array.Empty<string>());
        var second = resolver.Resolve("net8.0", Array.Empty<string>());

        Assert.True(first.IsExact, first.Description);
        Assert.Same(first, second);
        Assert.Contains("ref", first.Description);
    }

    [Fact]
    public void Missing_reference_assemblies_fall_back_to_the_runtime_and_say_so()
    {
        var empty = Directory.CreateTempSubdirectory("pg-refs-").FullName;
        try
        {
            var resolver = new ReferenceAssemblyResolver(dotnetRoot: empty, nugetRoot: empty, referenceAssembliesRoot: empty);

            var set = resolver.Resolve("net8.0", Array.Empty<string>());

            Assert.False(set.IsExact);
            Assert.NotEmpty(set.References);
        }
        finally
        {
            Directory.Delete(empty, recursive: true);
        }
    }

    [Fact]
    public async Task Approximate_references_are_reported_as_PG0018()
    {
        var result = await Verify(new ProjectContext { TargetFramework = "net99.0" }, "public class A { }");

        Assert.Contains(result.Diagnostics, d => d.Id == "PG0018" && d.Severity == DiagnosticSeverity.Info);
    }

    [Fact]
    public async Task AspNetCore_types_need_the_framework_reference()
    {
        const string code = "public class A { public Microsoft.AspNetCore.Http.HttpContext Context { get; set; } }";

        var without = await Verify(new ProjectContext(), code);
        var with = await Verify(new ProjectContext { FrameworkReferences = new[] { "Microsoft.AspNetCore.App" } }, code);

        Assert.True(without.HasErrors);
        Assert.False(with.HasErrors, string.Join("; ", with.Diagnostics.Select(d => d.Message)));
    }

    [Fact]
    public async Task Implicit_usings_are_applied_when_enabled()
    {
        const string code = "public class A { public List<int> Items { get; } = new(); }";

        var off = await Verify(new ProjectContext(), code);
        var on = await Verify(new ProjectContext { ImplicitUsings = true }, code);

        Assert.Contains(off.Diagnostics, d => d.Id == "CS0246");
        Assert.False(on.HasErrors);
    }

    [Fact]
    public async Task Explicit_global_usings_are_applied()
    {
        var result = await Verify(
            new ProjectContext { GlobalUsings = new[] { "System.Text" } },
            "public class A { public StringBuilder B { get; } = new(); }");

        Assert.False(result.HasErrors);
    }

    [Fact]
    public async Task Nullable_context_follows_the_project()
    {
        const string code = "public class A { public string Name { get; set; } }";

        var disabled = await Verify(new ProjectContext(), code);
        var enabled = await Verify(new ProjectContext { Nullable = "enable" }, code);

        Assert.DoesNotContain(disabled.Diagnostics, d => d.Id == "CS8618");
        Assert.Contains(enabled.Diagnostics, d => d.Id == "CS8618" && d.Origin == DiagnosticOrigin.Project);
    }

    [Fact]
    public async Task Generated_code_with_the_header_is_exempt_from_nullable_warnings()
    {
        var generated = Generation.Output.GeneratedFileHeader.Apply("public class G { private string _x; }");

        var result = await Verify(new ProjectContext { Nullable = "enable" }, "public class A { }", generated);

        Assert.DoesNotContain(result.Diagnostics, d => d.File == "Gen.cs" && d.Id.StartsWith("CS86", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Language_version_follows_the_project()
    {
        const string code = "namespace App;\npublic class A { }";

        var latest = await Verify(new ProjectContext(), code);
        var old = await Verify(new ProjectContext { LangVersion = "7.3" }, code);

        Assert.False(latest.HasErrors);
        Assert.True(old.HasErrors);
    }

    [Theory]
    [InlineData("net472", "7.3")]
    [InlineData("netstandard2.0", "7.3")]
    [InlineData("netstandard2.1", "8.0")]
    [InlineData("netcoreapp3.1", "8.0")]
    [InlineData("net6.0", "10.0")]
    [InlineData("net8.0", "12.0")]
    public void Default_language_version_follows_the_target_framework(string tfm, string expected)
    {
        Assert.Equal(expected, Microsoft.CodeAnalysis.CSharp.LanguageVersionFacts.ToDisplayString(RoslynStaticVerifier.DefaultLanguageVersion(tfm)));
    }

    [Fact]
    public async Task Net_framework_project_without_LangVersion_rejects_modern_syntax()
    {
        var refs = new ReferenceAssemblyResolver().Resolve("net472", Array.Empty<string>());
        if (!refs.IsExact) return; // .NET Framework reference assemblies not installed on this machine.

        var result = await Verify(new ProjectContext { TargetFramework = "net472" }, "namespace App;\npublic class A { }");

        Assert.True(result.HasErrors);
    }

    [Fact]
    public async Task Legacy_verifier_ignores_project_settings()
    {
        // The pre-improvement behaviour, kept as a measurement baseline.
        var result = await RoslynStaticVerifier.Legacy().VerifyAsync(
            new ProjectContext
            {
                ImplicitUsings = true,
                SourceFiles = new[] { new SourceFileDto { Path = "A.cs", Content = "public class A { public List<int> L { get; } = new(); }" } }
            },
            Array.Empty<GeneratedFile>());

        Assert.Contains(result.Diagnostics, d => d.Id == "CS0246");
    }

    [Fact]
    public async Task Preprocessor_symbols_follow_the_project()
    {
        const string code = "public class A {\n#if FEATURE_X\n Missing m;\n#endif\n}";

        Assert.False((await Verify(new ProjectContext(), code)).HasErrors);
        Assert.True((await Verify(new ProjectContext { PreprocessorSymbols = new[] { "FEATURE_X" } }, code)).HasErrors);
    }

    [Fact]
    public async Task Exe_projects_need_an_entry_point()
    {
        var library = await Verify(new ProjectContext(), "public class A { }");
        var exe = await Verify(new ProjectContext { OutputType = "Exe" }, "public class A { }");
        var topLevel = await Verify(new ProjectContext { OutputType = "Exe" }, "System.Console.WriteLine(1);");

        Assert.False(library.HasErrors);
        Assert.Contains(exe.Diagnostics, d => d.Id == "CS5001");
        Assert.False(topLevel.HasErrors);
    }

    [Fact]
    public async Task Diagnostics_are_tagged_with_their_origin()
    {
        var result = await Verify(new ProjectContext(), "public class A { Missing1 m; }", "public class G { Missing2 m; }");

        Assert.Contains(result.Diagnostics, d => d.Message.Contains("Missing1") && d.Origin == DiagnosticOrigin.Project);
        Assert.Contains(result.Diagnostics, d => d.Message.Contains("Missing2") && d.Origin == DiagnosticOrigin.Generated);
    }

    [Fact]
    public async Task Net_framework_projects_do_not_see_modern_apis()
    {
        var refs = new ReferenceAssemblyResolver().Resolve("net472", Array.Empty<string>());
        if (!refs.IsExact) return; // .NET Framework reference assemblies not installed on this machine.

        const string code = "public class A { public System.Text.Json.JsonDocument Doc { get; set; } }";

        Assert.False((await Verify(new ProjectContext(), code)).HasErrors);
        Assert.True((await Verify(new ProjectContext { TargetFramework = "net472" }, code)).HasErrors);
    }
}
