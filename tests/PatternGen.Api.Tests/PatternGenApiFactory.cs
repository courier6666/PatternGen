using System.IO;
using System.Reflection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PatternGen.Api.Tests;

public sealed class PatternGenApiFactory : WebApplicationFactory<Program>
{
    public static string RepoRoot { get; } = ResolveRepoRoot();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Templates:Path", Path.Combine(RepoRoot, "templates"));
    }

    public static string LoadSample(string relativePath)
        => File.ReadAllText(Path.Combine(RepoRoot, "samples", relativePath));

    private static string ResolveRepoRoot()
    {
        var dir = new DirectoryInfo(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PatternGen.sln")))
            dir = dir.Parent;
        if (dir is null)
            throw new DirectoryNotFoundException("Could not locate PatternGen.sln from test output path.");
        return dir.FullName;
    }
}
