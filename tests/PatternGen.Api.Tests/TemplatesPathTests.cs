using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PatternGen.Api.Tests;

public class TemplatesPathTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("pg-templates-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Rooted_path_is_used_as_is()
    {
        var rooted = Path.Combine(_root, "anywhere");
        Assert.Equal(rooted, TemplatesPathResolver.Resolve(rooted, Path.Combine(_root, "content"), Path.Combine(_root, "bin")));
    }

    [Fact]
    public void Relative_path_prefers_content_root()
    {
        var content = Directory.CreateDirectory(Path.Combine(_root, "content", "templates")).Parent!.FullName;
        var bin = Directory.CreateDirectory(Path.Combine(_root, "bin", "templates")).Parent!.FullName;

        Assert.Equal(Path.Combine(content, "templates"), TemplatesPathResolver.Resolve("templates", content, bin));
    }

    [Fact]
    public void Relative_path_falls_back_to_app_base_directory()
    {
        var content = Directory.CreateDirectory(Path.Combine(_root, "content")).FullName;
        var bin = Directory.CreateDirectory(Path.Combine(_root, "bin", "templates")).Parent!.FullName;

        Assert.Equal(Path.Combine(bin, "templates"), TemplatesPathResolver.Resolve("templates", content, bin));
    }

    [Fact]
    public void Missing_everywhere_reports_the_content_root_candidate()
    {
        var content = Path.Combine(_root, "content");

        Assert.Equal(Path.Combine(content, "templates"), TemplatesPathResolver.Resolve("templates", content, Path.Combine(_root, "bin")));
    }

    [Fact]
    public async Task Production_without_Templates_Path_uses_the_templates_shipped_with_the_build()
    {
        // No Templates:Path override and no appsettings.Development.json: the default "templates"
        // is not under the content root (src/PatternGen.Api), so the copy in the build output is used.
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b.UseEnvironment("Production"));

        var patterns = await factory.CreateClient().GetFromJsonAsync<string[]>("/api/patterns");

        Assert.NotNull(patterns);
        Assert.Equal(new[] { "Builder", "Composite", "Entity", "FactoryMethod", "Observer", "Strategy" }, patterns!.Order());
    }
}
