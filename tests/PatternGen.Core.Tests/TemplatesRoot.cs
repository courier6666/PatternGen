using System.IO;
using System.Reflection;

namespace PatternGen.Core.Tests;

internal static class TemplatesRoot
{
    public static string RepoRoot { get; } = Resolve();

    public static string Path(params string[] parts)
        => System.IO.Path.Combine(new[] { RepoRoot }.Concat(parts).ToArray());

    private static string Resolve()
    {
        var dir = new DirectoryInfo(System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!);
        while (dir is not null && !File.Exists(System.IO.Path.Combine(dir.FullName, "PatternGen.sln")))
            dir = dir.Parent;
        if (dir is null)
            throw new DirectoryNotFoundException("Could not locate PatternGen.sln from test output path.");
        return dir.FullName;
    }
}
