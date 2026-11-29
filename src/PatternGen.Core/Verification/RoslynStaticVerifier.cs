using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using PatternGen.Contracts;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Verification;

/// <summary>
/// Compiles the project context plus the generated files the way the user's project would be compiled:
/// its target framework's reference assemblies, output kind, nullable context, language version,
/// preprocessor symbols and global usings (explicit and SDK implicit ones).
/// </summary>
public sealed class RoslynStaticVerifier : IStaticVerifier
{
    private const string DefaultAssemblyName = "PatternGen.Verify";
    private const string GlobalUsingsPath = "PatternGen.GlobalUsings.g.cs";

    private static readonly string[] SdkImplicitUsings =
    {
        "System", "System.Collections.Generic", "System.IO", "System.Linq",
        "System.Net.Http", "System.Threading", "System.Threading.Tasks"
    };

    private static readonly string[] WebSdkImplicitUsings =
    {
        "System.Net.Http.Json", "Microsoft.AspNetCore.Builder", "Microsoft.AspNetCore.Hosting",
        "Microsoft.AspNetCore.Http", "Microsoft.AspNetCore.Routing", "Microsoft.Extensions.Configuration",
        "Microsoft.Extensions.DependencyInjection", "Microsoft.Extensions.Hosting", "Microsoft.Extensions.Logging"
    };

    private readonly ReferenceAssemblyResolver _references;
    private readonly bool _legacy;

    public RoslynStaticVerifier(ReferenceAssemblyResolver? references = null)
        : this(references, legacy: false)
    {
    }

    private RoslynStaticVerifier(ReferenceAssemblyResolver? references, bool legacy)
    {
        _references = references ?? new ReferenceAssemblyResolver();
        _legacy = legacy;
    }

    /// <summary>
    /// The verification PatternGen did before project-aware verification, kept as a measurement baseline:
    /// every assembly loaded by the backend process as references, a library with default compiler settings,
    /// and the project's target framework, output type, nullable, language version and usings ignored.
    /// </summary>
    public static RoslynStaticVerifier Legacy() => new(null, legacy: true);

    public Task<VerificationResult> VerifyAsync(
        ProjectContext context,
        IReadOnlyList<GeneratedFile> files,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = new List<DiagnosticDto>();
        if (_legacy)
            context = new ProjectContext { ProjectName = context.ProjectName, SourceFiles = context.SourceFiles, References = context.References };
        var parseOptions = _legacy ? CSharpParseOptions.Default : BuildParseOptions(context, diagnostics);

        var trees = new List<SyntaxTree>();
        var globalUsings = GlobalUsings(context);
        if (globalUsings.Count > 0)
        {
            var text = string.Concat(globalUsings.Select(u => $"global using global::{u};\n"));
            trees.Add(CSharpSyntaxTree.ParseText(text, parseOptions, GlobalUsingsPath, cancellationToken: cancellationToken));
        }
        trees.AddRange(context.SourceFiles.Select(f =>
            CSharpSyntaxTree.ParseText(f.Content, parseOptions, f.Path, cancellationToken: cancellationToken)));
        trees.AddRange(files.Select(g =>
            CSharpSyntaxTree.ParseText(g.Content, parseOptions, g.RelativePath, cancellationToken: cancellationToken)));

        var referenceSet = _legacy
            ? LegacyReferences.Value
            : _references.Resolve(context.TargetFramework, context.FrameworkReferences);
        if (!referenceSet.IsExact && !_legacy)
        {
            diagnostics.Add(new DiagnosticDto
            {
                Severity = Contracts.DiagnosticSeverity.Info,
                Id = PgErrorCode.ReferenceAssembliesNotFound,
                Message = $"Verified with approximate references: {referenceSet.Description}.",
                Origin = DiagnosticOrigin.Compilation
            });
        }

        var compilation = CSharpCompilation.Create(
            assemblyName: string.IsNullOrEmpty(context.ProjectName) ? DefaultAssemblyName : context.ProjectName,
            syntaxTrees: trees,
            references: referenceSet.References.Concat(UserReferences(context)),
            options: new CSharpCompilationOptions(
                OutputKindOf(context.OutputType),
                nullableContextOptions: NullableOf(context.Nullable)));

        var generatedPaths = new HashSet<string>(files.Select(f => f.RelativePath), StringComparer.Ordinal);
        foreach (var d in compilation.GetDiagnostics(cancellationToken))
        {
            if (d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Hidden) continue;
            diagnostics.Add(MapDiagnostic(d, generatedPaths));
        }

        return Task.FromResult(new VerificationResult(diagnostics));
    }

    private static readonly Lazy<ReferenceSet> LegacyReferences = new(() =>
    {
        var refs = new List<MetadataReference>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string tpa)
        {
            foreach (var path in tpa.Split(Path.PathSeparator))
            {
                if (path.Length > 0 && File.Exists(path) && seen.Add(Path.GetFileName(path)))
                    refs.Add(MetadataReference.CreateFromFile(path));
            }
        }
        return new ReferenceSet(refs, IsExact: false, "every assembly loaded by the backend process (legacy)");
    });

    /// <summary>
    /// The C# version MSBuild uses when a project does not set LangVersion, which depends on the target framework
    /// (e.g. .NET Framework → 7.3, .NET 8 → 12).
    /// </summary>
    public static LanguageVersion DefaultLanguageVersion(string? targetFramework)
    {
        var tfm = TargetFrameworkInfo.Parse(targetFramework);
        var text = tfm switch
        {
            null => "latest",
            { Family: TargetFrameworkInfo.NetFramework } => "7.3",
            { Family: TargetFrameworkInfo.NetStandard } => tfm.Version >= new Version(2, 1) ? "8.0" : "7.3",
            { Version.Major: < 3 } => "7.3",
            { Version.Major: 3 } => "8.0",
            { Version.Major: >= 5 } v => (v.Version.Major + 4).ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ => "latest"
        };
        return LanguageVersionFacts.TryParse(text, out var version) ? version : LanguageVersion.Latest;
    }

    private static CSharpParseOptions BuildParseOptions(ProjectContext context, List<DiagnosticDto> diagnostics)
    {
        var version = DefaultLanguageVersion(context.TargetFramework);
        if (!string.IsNullOrWhiteSpace(context.LangVersion) && !LanguageVersionFacts.TryParse(context.LangVersion, out version))
        {
            version = LanguageVersion.Latest;
            diagnostics.Add(new DiagnosticDto
            {
                Severity = Contracts.DiagnosticSeverity.Warning,
                Id = PgErrorCode.InvalidOptionValue,
                Message = $"LangVersion '{context.LangVersion}' is not recognised; verified with the latest language version.",
                Origin = DiagnosticOrigin.Compilation
            });
        }

        return new CSharpParseOptions(version, preprocessorSymbols: context.PreprocessorSymbols.Where(s => !string.IsNullOrWhiteSpace(s)));
    }

    private static IReadOnlyList<string> GlobalUsings(ProjectContext context)
    {
        var list = new List<string>();
        var isNetCore = TargetFrameworkInfo.Parse(context.TargetFramework)?.Family == TargetFrameworkInfo.NetCoreApp;
        if (context.ImplicitUsings && isNetCore)
        {
            list.AddRange(SdkImplicitUsings);
            if (context.FrameworkReferences.Contains("Microsoft.AspNetCore.App", StringComparer.OrdinalIgnoreCase))
                list.AddRange(WebSdkImplicitUsings);
        }
        list.AddRange(context.GlobalUsings.Where(u => !string.IsNullOrWhiteSpace(u)).Select(u => u.Trim()));
        return list.Distinct(StringComparer.Ordinal).ToList();
    }

    private static IEnumerable<MetadataReference> UserReferences(ProjectContext context)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in context.References)
        {
            if (!string.IsNullOrEmpty(r) && File.Exists(r) && seen.Add(Path.GetFileName(r)))
                yield return MetadataReference.CreateFromFile(r);
        }
    }

    private static OutputKind OutputKindOf(string? outputType) => outputType?.Trim().ToLowerInvariant() switch
    {
        "exe" => OutputKind.ConsoleApplication,
        "winexe" => OutputKind.WindowsApplication,
        _ => OutputKind.DynamicallyLinkedLibrary
    };

    private static NullableContextOptions NullableOf(string? nullable) => nullable?.Trim().ToLowerInvariant() switch
    {
        "enable" => NullableContextOptions.Enable,
        "warnings" => NullableContextOptions.Warnings,
        "annotations" => NullableContextOptions.Annotations,
        _ => NullableContextOptions.Disable
    };

    private static DiagnosticDto MapDiagnostic(Diagnostic diagnostic, HashSet<string> generatedPaths)
    {
        var span = diagnostic.Location.GetLineSpan();
        var hasSpan = diagnostic.Location.IsInSource && span.IsValid;
        var file = hasSpan ? span.Path : null;

        return new DiagnosticDto
        {
            Severity = MapSeverity(diagnostic.Severity),
            Id = diagnostic.Id,
            Message = diagnostic.GetMessage(),
            File = file,
            Line = hasSpan ? span.StartLinePosition.Line + 1 : null,
            Column = hasSpan ? span.StartLinePosition.Character + 1 : null,
            Origin = file is null || file == GlobalUsingsPath ? DiagnosticOrigin.Compilation
                : generatedPaths.Contains(file) ? DiagnosticOrigin.Generated
                : DiagnosticOrigin.Project
        };
    }

    private static Contracts.DiagnosticSeverity MapSeverity(Microsoft.CodeAnalysis.DiagnosticSeverity severity)
        => severity switch
        {
            Microsoft.CodeAnalysis.DiagnosticSeverity.Error => Contracts.DiagnosticSeverity.Error,
            Microsoft.CodeAnalysis.DiagnosticSeverity.Warning => Contracts.DiagnosticSeverity.Warning,
            Microsoft.CodeAnalysis.DiagnosticSeverity.Info => Contracts.DiagnosticSeverity.Info,
            _ => Contracts.DiagnosticSeverity.Hidden
        };
}
