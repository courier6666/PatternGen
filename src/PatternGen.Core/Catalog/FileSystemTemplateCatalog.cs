using System.Text.Json;
using PatternGen.Core.Generation.Ast;
using PatternGen.Core.Generation.Parser;

namespace PatternGen.Core.Catalog;

public sealed class FileSystemTemplateCatalog : ITemplateCatalog
{
    private const string TemplateFileSuffix = ".cs.tpl";

    private readonly Dictionary<string, PatternManifest> _manifests
        = new(StringComparer.Ordinal);

    public FileSystemTemplateCatalog(string rootPath)
    {
        if (!Directory.Exists(rootPath))
            throw new CatalogLoadException($"Template root '{rootPath}' does not exist.");

        var parser = new TemplateParser();

        foreach (var folder in Directory.EnumerateDirectories(rootPath))
        {
            var manifestPath = Path.Combine(folder, "pattern.json");
            if (!File.Exists(manifestPath)) continue;

            PatternManifest manifest;
            try
            {
                manifest = LoadManifest(folder, manifestPath, parser);
            }
            catch (JsonException ex)
            {
                throw new CatalogLoadException(
                    $"Pattern manifest '{manifestPath}' is not valid JSON: {ex.Message}", ex);
            }

            if (_manifests.ContainsKey(manifest.PatternType))
                throw new CatalogLoadException(
                    $"Duplicate pattern type '{manifest.PatternType}' in catalog.");
            _manifests[manifest.PatternType] = manifest;
        }
    }

    public IReadOnlyList<string> GetPatternTypes()
        => _manifests.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();

    public bool TryGet(string patternType, out PatternManifest manifest)
        => _manifests.TryGetValue(patternType, out manifest!);

    private static PatternManifest LoadManifest(string folder, string manifestPath, TemplateParser parser)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new CatalogLoadException($"pattern.json in '{folder}' must be a JSON object.");

        var patternType = ReadRequiredString(root, "pattern", manifestPath);

        var constraintSchema = ReadStringMap(root, "constraints");

        return new PatternManifest
        {
            PatternType = patternType,
            Description = root.TryGetProperty("description", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null,
            RoleSchema = ReadStringMap(root, "roles"),
            OptionSchema = ReadStringMap(root, "options"),
            ConstraintSchema = constraintSchema,
            RequiredRoles = ReadStrings(root, "required"),
            Specification = ReadSpecification(root),
            ConstraintChecks = ReadConstraintChecks(root, constraintSchema, manifestPath),
            Templates = ReadTemplates(folder, root, parser, manifestPath)
        };
    }

    private static IReadOnlyList<string> ReadStrings(JsonElement obj, string prop)
    {
        if (!obj.TryGetProperty(prop, out var p) || p.ValueKind != JsonValueKind.Array)
            return Array.Empty<string>();
        return p.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.String).Select(i => i.GetString()!).ToArray();
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<SpecificationCheck>> ReadConstraintChecks(
        JsonElement obj, IReadOnlyDictionary<string, string> constraintSchema, string manifestPath)
    {
        var dict = new Dictionary<string, IReadOnlyList<SpecificationCheck>>(StringComparer.Ordinal);
        if (!obj.TryGetProperty("constraintChecks", out var p) || p.ValueKind != JsonValueKind.Object)
            return dict;

        foreach (var kv in p.EnumerateObject())
        {
            if (!constraintSchema.ContainsKey(kv.Name))
                throw new CatalogLoadException(
                    $"constraintChecks key '{kv.Name}' is not a declared constraint ({manifestPath}).");
            if (kv.Value.ValueKind != JsonValueKind.Array)
                throw new CatalogLoadException(
                    $"constraintChecks '{kv.Name}' must be an array of predicate expressions ({manifestPath}).");
            dict[kv.Name] = kv.Value.EnumerateArray()
                .Where(i => i.ValueKind == JsonValueKind.String)
                .Select(i => SpecificationParser.Parse(i.GetString()!))
                .ToArray();
        }
        return dict;
    }

    private static string ReadRequiredString(JsonElement obj, string prop, string manifestPath)
    {
        if (!obj.TryGetProperty(prop, out var p) || p.ValueKind != JsonValueKind.String)
            throw new CatalogLoadException($"Missing required string '{prop}' in '{manifestPath}'.");
        return p.GetString()!;
    }

    private static string? ReadOptionalPath(JsonElement item, string prop, string fileName, string manifestPath)
    {
        if (!item.TryGetProperty(prop, out var p)) return null;
        var value = p.ValueKind == JsonValueKind.String ? p.GetString()!.Trim() : string.Empty;
        if (!ContextPath.IsMatch(value))
            throw new CatalogLoadException(
                $"'{prop}' of template '{fileName}' must be a context path such as 'roles.concreteObservers' ({manifestPath}).");
        return value;
    }

    private static readonly System.Text.RegularExpressions.Regex ContextPath = new(
        @"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$",
        System.Text.RegularExpressions.RegexOptions.Compiled);

    private static IReadOnlyDictionary<string, string> ReadStringMap(JsonElement obj, string prop)
    {
        if (!obj.TryGetProperty(prop, out var p) || p.ValueKind != JsonValueKind.Object)
            return new Dictionary<string, string>();
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var kv in p.EnumerateObject())
            dict[kv.Name] = kv.Value.ValueKind == JsonValueKind.String ? kv.Value.GetString()! : string.Empty;
        return dict;
    }

    private static IReadOnlyList<SpecificationCheck> ReadSpecification(JsonElement obj)
    {
        if (!obj.TryGetProperty("specification", out var p) || p.ValueKind != JsonValueKind.Array)
            return Array.Empty<SpecificationCheck>();
        var list = new List<SpecificationCheck>();
        foreach (var item in p.EnumerateArray())
            if (item.ValueKind == JsonValueKind.String)
                list.Add(SpecificationParser.Parse(item.GetString()!));
        return list;
    }

    private static IReadOnlyList<PatternTemplate> ReadTemplates(
        string folder, JsonElement obj, TemplateParser parser, string manifestPath)
    {
        if (!obj.TryGetProperty("templates", out var p) || p.ValueKind != JsonValueKind.Array)
            throw new CatalogLoadException($"'{manifestPath}' is missing the 'templates' array.");

        var list = new List<PatternTemplate>();
        foreach (var item in p.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
                throw new CatalogLoadException($"Each entry in 'templates' must be an object ({manifestPath}).");

            var fileName = ReadRequiredString(item, "file", manifestPath);
            var outputPath = ReadRequiredString(item, "output", manifestPath);

            if (!fileName.EndsWith(TemplateFileSuffix, StringComparison.Ordinal))
                throw new CatalogLoadException(
                    $"Template file '{fileName}' must end with '{TemplateFileSuffix}' ({manifestPath}).");

            var templatePath = Path.Combine(folder, fileName);
            if (!File.Exists(templatePath))
                throw new CatalogLoadException($"Template file '{templatePath}' does not exist.");

            TemplateTree body;
            TemplateTree outputTree;
            try
            {
                body = parser.Parse(File.ReadAllText(templatePath));
            }
            catch (TemplateParseException ex)
            {
                throw new CatalogLoadException($"Failed to parse template '{templatePath}': {ex.Message}", ex);
            }
            try
            {
                outputTree = parser.Parse(outputPath);
            }
            catch (TemplateParseException ex)
            {
                throw new CatalogLoadException(
                    $"Failed to parse output path '{outputPath}' for template '{fileName}': {ex.Message}", ex);
            }

            list.Add(new PatternTemplate
            {
                File = fileName,
                Body = body,
                OutputPath = outputTree,
                Foreach = ReadOptionalPath(item, "foreach", fileName, manifestPath),
                When = ReadOptionalPath(item, "when", fileName, manifestPath),
                Scaffold = item.TryGetProperty("scaffold", out var s) && s.ValueKind == JsonValueKind.True
            });
        }
        return list;
    }
}
