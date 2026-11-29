using PatternGen.Core.Catalog;

namespace PatternGen.Core.Tests;

public class FileSystemTemplateCatalogTests
{
    private static FileSystemTemplateCatalog LoadRealCatalog()
        => new(TemplatesRoot.Path("templates"));

    [Fact]
    public void Discovers_observer_pattern_type()
    {
        var catalog = LoadRealCatalog();

        Assert.Contains("Observer", catalog.GetPatternTypes());
    }

    [Fact]
    public void TryGet_returns_false_for_unknown_pattern()
    {
        var catalog = LoadRealCatalog();

        Assert.False(catalog.TryGet("Nope", out _));
    }

    [Fact]
    public void Observer_manifest_has_specification_and_templates()
    {
        var catalog = LoadRealCatalog();

        Assert.True(catalog.TryGet("Observer", out var manifest));
        Assert.Equal(3, manifest.Specification.Count);
        Assert.Contains(manifest.Specification, s => s.Name == "IsClass");
        Assert.Contains(manifest.Specification, s => s.Name == "IsInterface");
        Assert.Contains(manifest.Specification, s => s.Name == "NotSame");
        Assert.Equal(3, manifest.Templates.Count);
        Assert.Contains(manifest.Templates, t => t.File == "Subject.cs.tpl" && !t.Scaffold && t.Foreach is null);
        Assert.Contains(manifest.Templates, t => t.File == "Observer.cs.tpl" && !t.Scaffold);
        Assert.Contains(manifest.Templates, t => t.File == "ConcreteObserver.cs.tpl" && t.Scaffold && t.Foreach == "roles.concreteObservers");
        Assert.Equal(new[] { "subject", "observer" }, manifest.RequiredRoles);
        Assert.Equal("ExistsInProject", Assert.Single(manifest.ConstraintChecks["subjectMustExist"]).Name);
    }

    [Fact]
    public void Observer_manifest_schemas_are_exposed()
    {
        var catalog = LoadRealCatalog();

        Assert.True(catalog.TryGet("Observer", out var manifest));
        Assert.Equal("string", manifest.RoleSchema["subject"]);
        Assert.Equal("set<string>", manifest.RoleSchema["concreteObservers"]);
        Assert.Equal("bool", manifest.ConstraintSchema["mustHaveSubscribe"]);
    }

    [Fact]
    public void Throws_when_root_folder_is_missing()
    {
        Assert.Throws<CatalogLoadException>(() => new FileSystemTemplateCatalog("Z:/nope/does/not/exist"));
    }
}
