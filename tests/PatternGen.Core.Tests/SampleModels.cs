using System.IO;
using System.Reflection;

namespace PatternGen.Core.Tests;

internal static class SampleModels
{
    public static string LoadOrderObserver() => LoadFromRepo("samples", "order-observer.model.json");

    private static string LoadFromRepo(params string[] parts)
    {
        var dir = new DirectoryInfo(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PatternGen.sln")))
            dir = dir.Parent;
        if (dir is null)
            throw new DirectoryNotFoundException("Could not locate PatternGen.sln from test output path.");
        return File.ReadAllText(Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray()));
    }
}
