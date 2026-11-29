using System.Collections.Generic;

namespace PatternGen.Contracts;

public sealed record ProjectContext
{
    public string ProjectName { get; init; } = string.Empty;

    public string RootNamespace { get; init; } = string.Empty;

    /// <summary>Short TFM ("net8.0", "net472") or a moniker (".NETCoreApp,Version=v8.0").</summary>
    public string TargetFramework { get; init; } = "net8.0";

    /// <summary>MSBuild OutputType: "Library", "Exe" or "WinExe".</summary>
    public string OutputType { get; init; } = "Library";

    /// <summary>MSBuild Nullable: "enable", "disable", "warnings" or "annotations". Null means disabled.</summary>
    public string? Nullable { get; init; }

    /// <summary>MSBuild LangVersion ("12", "latest", "preview"). Null means the compiler's latest.</summary>
    public string? LangVersion { get; init; }

    /// <summary>MSBuild ImplicitUsings. When true, the SDK's default global usings are applied.</summary>
    public bool ImplicitUsings { get; init; }

    /// <summary>Additional global usings (MSBuild &lt;Using Include="..." /&gt; items).</summary>
    public IReadOnlyList<string> GlobalUsings { get; init; } = System.Array.Empty<string>();

    /// <summary>MSBuild DefineConstants, split into symbols.</summary>
    public IReadOnlyList<string> PreprocessorSymbols { get; init; } = System.Array.Empty<string>();

    /// <summary>Shared frameworks beyond the base one, e.g. "Microsoft.AspNetCore.App".</summary>
    public IReadOnlyList<string> FrameworkReferences { get; init; } = System.Array.Empty<string>();

    public IReadOnlyList<SourceFileDto> SourceFiles { get; init; } = System.Array.Empty<SourceFileDto>();

    public IReadOnlyList<string> References { get; init; } = System.Array.Empty<string>();

    public IReadOnlyList<string> ProjectReferences { get; init; } = System.Array.Empty<string>();
}
