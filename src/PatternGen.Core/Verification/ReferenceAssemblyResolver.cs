using System.Collections.Concurrent;
using System.Reflection.PortableExecutable;
using Microsoft.CodeAnalysis;

namespace PatternGen.Core.Verification;

/// <summary>
/// Finds the reference assemblies of the user's target framework on this machine and caches them per framework:
/// <list type="bullet">
/// <item>.NET 5+ / .NET Core: <c>&lt;dotnet&gt;/packs/&lt;Framework&gt;.Ref/&lt;version&gt;/ref/netX.Y</c>, then the NuGet cache.
/// Shared frameworks beyond the base one (Microsoft.AspNetCore.App, ...) come from <see cref="Resolve"/>'s
/// frameworkReferences.</item>
/// <item>.NET Framework: <c>Reference Assemblies\Microsoft\Framework\.NETFramework\vX</c> (+ Facades), then the NuGet cache.</item>
/// <item>.NET Standard: <c>packs/NETStandard.Library.Ref</c> (2.1) or the NuGet cache (2.0).</item>
/// </list>
/// When nothing is found, it falls back to the backend's own base runtime (Microsoft.NETCore.App only,
/// never ASP.NET) and reports it with <see cref="ReferenceSet.IsExact"/> = false.
/// </summary>
public sealed class ReferenceAssemblyResolver
{
    private readonly ConcurrentDictionary<string, ReferenceSet> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly string? _dotnetRoot;
    private readonly string _nugetRoot;
    private readonly string? _referenceAssembliesRoot;

    public ReferenceAssemblyResolver(string? dotnetRoot = null, string? nugetRoot = null, string? referenceAssembliesRoot = null)
    {
        _dotnetRoot = dotnetRoot ?? DefaultDotnetRoot();
        _nugetRoot = nugetRoot
            ?? Environment.GetEnvironmentVariable("NUGET_PACKAGES")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        _referenceAssembliesRoot = referenceAssembliesRoot ?? DefaultReferenceAssembliesRoot();
    }

    public ReferenceSet Resolve(string? targetFramework, IReadOnlyList<string> frameworkReferences)
    {
        var frameworks = frameworkReferences.Where(f => !string.IsNullOrWhiteSpace(f))
            .Select(f => f.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray();
        var key = $"{targetFramework}|{string.Join(";", frameworks)}";
        return _cache.GetOrAdd(key, _ => Load(TargetFrameworkInfo.Parse(targetFramework), targetFramework, frameworks));
    }

    private ReferenceSet Load(TargetFrameworkInfo? tfm, string? requested, IReadOnlyList<string> frameworks)
    {
        if (tfm is not null)
        {
            var dirs = new List<string>();
            var baseDir = FindBaseDirectory(tfm);
            if (baseDir is not null)
            {
                dirs.Add(baseDir);
                if (tfm.Family == TargetFrameworkInfo.NetFramework && Directory.Exists(Path.Combine(baseDir, "Facades")))
                    dirs.Add(Path.Combine(baseDir, "Facades"));

                var missing = new List<string>();
                if (tfm.Family == TargetFrameworkInfo.NetCoreApp)
                {
                    foreach (var fw in frameworks.Where(f => !f.Equals("Microsoft.NETCore.App", StringComparison.OrdinalIgnoreCase)))
                    {
                        var fwDir = FindPackDirectory(fw + ".Ref", tfm);
                        if (fwDir is null) missing.Add(fw); else dirs.Add(fwDir);
                    }
                }

                var description = $"reference assemblies for {tfm.Folder} from {baseDir}";
                if (missing.Count > 0) description += $"; not found: {string.Join(", ", missing)}";
                return new ReferenceSet(LoadDirectories(dirs), missing.Count == 0, description);
            }
        }

        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        return new ReferenceSet(
            LoadDirectories(new[] { runtimeDir }),
            IsExact: false,
            $"reference assemblies for '{requested}' were not found; used the backend runtime at {runtimeDir}");
    }

    private string? FindBaseDirectory(TargetFrameworkInfo tfm) => tfm.Family switch
    {
        TargetFrameworkInfo.NetCoreApp => FindPackDirectory("Microsoft.NETCore.App.Ref", tfm),
        TargetFrameworkInfo.NetStandard => FindPackDirectory("NETStandard.Library.Ref", tfm)
            ?? FindInNuGet("netstandard.library", "2.0.", Path.Combine("build", tfm.Folder, "ref")),
        TargetFrameworkInfo.NetFramework => FindNetFramework(tfm),
        _ => null
    };

    /// <summary>packs/&lt;pack&gt;/&lt;highest X.Y.*&gt;/ref/&lt;tfm&gt;, then the NuGet cache.</summary>
    private string? FindPackDirectory(string pack, TargetFrameworkInfo tfm)
    {
        var prefix = tfm.Family == TargetFrameworkInfo.NetStandard ? "2.1." : $"{tfm.Version.Major}.{tfm.Version.Minor}.";
        var sub = Path.Combine("ref", tfm.Folder);

        if (_dotnetRoot is not null)
        {
            var found = HighestVersionWith(Path.Combine(_dotnetRoot, "packs", pack), prefix, sub);
            if (found is not null) return found;
        }
        return FindInNuGet(pack.ToLowerInvariant(), prefix, sub);
    }

    private string? FindInNuGet(string id, string versionPrefix, string sub)
        => HighestVersionWith(Path.Combine(_nugetRoot, id), versionPrefix, sub);

    private string? FindNetFramework(TargetFrameworkInfo tfm)
    {
        if (_referenceAssembliesRoot is not null)
        {
            var dir = Path.Combine(_referenceAssembliesRoot, tfm.Folder);
            if (File.Exists(Path.Combine(dir, "mscorlib.dll"))) return dir;
        }
        var id = "microsoft.netframework.referenceassemblies." + tfm.Folder.TrimStart('v').Replace(".", string.Empty).Insert(0, "net");
        return HighestVersionWith(Path.Combine(_nugetRoot, id), string.Empty, Path.Combine("build", TargetFrameworkInfo.NetFramework, tfm.Folder));
    }

    private static string? HighestVersionWith(string packRoot, string versionPrefix, string sub)
    {
        if (!Directory.Exists(packRoot)) return null;
        return Directory.EnumerateDirectories(packRoot)
            .Select(d => (Dir: d, Name: Path.GetFileName(d)))
            .Where(d => d.Name.StartsWith(versionPrefix, StringComparison.OrdinalIgnoreCase))
            .Select(d => (d.Dir, Version: Version.TryParse(d.Name.Split('-')[0], out var v) ? v : new Version(0, 0)))
            .OrderByDescending(d => d.Version)
            .Select(d => Path.Combine(d.Dir, sub))
            .FirstOrDefault(Directory.Exists);
    }

    private static IReadOnlyList<MetadataReference> LoadDirectories(IEnumerable<string> dirs)
    {
        var refs = new List<MetadataReference>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var dir in dirs)
        {
            foreach (var file in Directory.EnumerateFiles(dir, "*.dll"))
            {
                if (seen.Add(Path.GetFileName(file)) && HasMetadata(file))
                    refs.Add(MetadataReference.CreateFromFile(file));
            }
        }
        return refs;
    }

    private static bool HasMetadata(string file)
    {
        try
        {
            using var stream = File.OpenRead(file);
            using var pe = new PEReader(stream);
            return pe.HasMetadata;
        }
        catch (Exception ex) when (ex is IOException or BadImageFormatException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string? DefaultDotnetRoot()
    {
        var fromEnv = Environment.GetEnvironmentVariable("DOTNET_ROOT");
        if (!string.IsNullOrEmpty(fromEnv) && Directory.Exists(Path.Combine(fromEnv, "packs"))) return fromEnv;

        // <root>/shared/Microsoft.NETCore.App/<version>/System.Private.CoreLib.dll
        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location);
        var root = runtimeDir is null ? null : Directory.GetParent(runtimeDir)?.Parent?.Parent?.FullName;
        return root is not null && Directory.Exists(Path.Combine(root, "packs")) ? root : null;
    }

    private static string? DefaultReferenceAssembliesRoot()
    {
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        if (string.IsNullOrEmpty(programFiles)) return null;
        var dir = Path.Combine(programFiles, "Reference Assemblies", "Microsoft", "Framework", TargetFrameworkInfo.NetFramework);
        return Directory.Exists(dir) ? dir : null;
    }
}
