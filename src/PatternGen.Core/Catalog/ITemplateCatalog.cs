namespace PatternGen.Core.Catalog;

public interface ITemplateCatalog
{
    IReadOnlyList<string> GetPatternTypes();

    bool TryGet(string patternType, out PatternManifest manifest);
}
