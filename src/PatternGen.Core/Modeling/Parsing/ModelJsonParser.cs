using System.Text.Json;
using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Modeling.Parsing;

public sealed class ModelJsonParser
{
    public ModelParseResult Parse(string json)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            return ModelParseResult.Fail(
                PgDiagnostic.Error(PgErrorCode.ModelParse, $"Model JSON is not valid: {ex.Message}"));
        }

        using (doc)
        {
            return Parse(doc.RootElement);
        }
    }

    public ModelParseResult Parse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return ModelParseResult.Fail(
                PgDiagnostic.Error(PgErrorCode.ModelParse, "Model root must be a JSON object."));
        }

        var usings = ReadStringArray(root, "usings");
        var entities = new List<Entity>();
        if (root.TryGetProperty("entities", out var ents) && ents.ValueKind == JsonValueKind.Array)
        {
            int i = 0;
            foreach (var e in ents.EnumerateArray())
            {
                var parsed = ParseEntity(e, i++);
                if (parsed is null)
                {
                    return ModelParseResult.Fail(
                        PgDiagnostic.Error(PgErrorCode.ModelParse, $"entities[{i - 1}] must be a JSON object."));
                }
                entities.Add(parsed);
            }
        }

        var patterns = new List<PatternSpec>();
        if (root.TryGetProperty("patterns", out var pats) && pats.ValueKind == JsonValueKind.Array)
        {
            int i = 0;
            foreach (var p in pats.EnumerateArray())
            {
                var parsed = ParsePattern(p, i++);
                if (parsed is null)
                {
                    return ModelParseResult.Fail(
                        PgDiagnostic.Error(PgErrorCode.ModelParse, $"patterns[{i - 1}] must be a JSON object."));
                }
                patterns.Add(parsed);
            }
        }

        return ModelParseResult.Ok(new ModelRoot
        {
            Namespace = ReadString(root, "namespace"),
            Usings = usings,
            Entities = entities,
            Patterns = patterns
        });
    }

    private static Entity? ParseEntity(JsonElement e, int index)
    {
        if (e.ValueKind != JsonValueKind.Object) return null;

        var kind = EntityKind.Class;
        if (e.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String)
        {
            kind = (t.GetString() ?? "class").ToLowerInvariant() switch
            {
                "interface" => EntityKind.Interface,
                "abstract" => EntityKind.Abstract,
                _ => EntityKind.Class
            };
        }

        return new Entity
        {
            Name = ReadString(e, "name") ?? string.Empty,
            Usings = ReadStringArray(e, "usings"),
            Type = kind,
            Properties = ReadArray(e, "properties", ParseProperty),
            Methods = ReadArray(e, "methods", ParseMethod),
            BaseClass = ReadString(e, "baseClass"),
            Interfaces = ReadStringArray(e, "interfaces"),
            Attributes = ReadArray(e, "attributes", ParseAttribute)
        };
    }

    private static PropertyDef ParseProperty(JsonElement e) => new()
    {
        Name = ReadString(e, "name") ?? string.Empty,
        Type = ReadString(e, "type") ?? string.Empty,
        Modifiers = ReadStringArray(e, "modifiers")
    };

    private static MethodDef ParseMethod(JsonElement e) => new()
    {
        Name = ReadString(e, "name") ?? string.Empty,
        ReturnType = ReadString(e, "returnType") ?? "void",
        Params = ReadArray(e, "params", pe => new ParamDef
        {
            Name = ReadString(pe, "name") ?? string.Empty,
            Type = ReadString(pe, "type") ?? string.Empty
        }),
        Modifiers = ReadStringArray(e, "modifiers")
    };

    private static AttributeDef ParseAttribute(JsonElement e) => new()
    {
        Type = ReadString(e, "type") ?? string.Empty,
        Arguments = ReadArray(e, "arguments", ae => new AttributeArg
        {
            Name = ReadString(ae, "name"),
            Value = ae.TryGetProperty("value", out var v) ? JsonValueReader.Read(v) : null
        })
    };

    private static PatternSpec? ParsePattern(JsonElement e, int index)
    {
        if (e.ValueKind != JsonValueKind.Object) return null;

        return new PatternSpec
        {
            Pattern = ReadString(e, "pattern") ?? string.Empty,
            Target = ReadString(e, "target") ?? string.Empty,
            Namespace = ReadString(e, "namespace"),
            Roles = ReadDictionary(e, "roles"),
            Options = ReadDictionary(e, "options"),
            Constraints = ReadDictionary(e, "constraints"),
            Usings = ReadStringArray(e, "usings")
        };
    }

    private static string? ReadString(JsonElement obj, string prop)
        => obj.TryGetProperty(prop, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

    private static IReadOnlyList<string> ReadStringArray(JsonElement obj, string prop)
    {
        if (!obj.TryGetProperty(prop, out var p) || p.ValueKind != JsonValueKind.Array)
            return Array.Empty<string>();
        var list = new List<string>();
        foreach (var item in p.EnumerateArray())
            if (item.ValueKind == JsonValueKind.String)
                list.Add(item.GetString()!);
        return list;
    }

    private static IReadOnlyList<T> ReadArray<T>(JsonElement obj, string prop, Func<JsonElement, T> map)
    {
        if (!obj.TryGetProperty(prop, out var p) || p.ValueKind != JsonValueKind.Array)
            return Array.Empty<T>();
        var list = new List<T>();
        foreach (var item in p.EnumerateArray())
            list.Add(map(item));
        return list;
    }

    private static IReadOnlyDictionary<string, object?> ReadDictionary(JsonElement obj, string prop)
    {
        if (!obj.TryGetProperty(prop, out var p) || p.ValueKind != JsonValueKind.Object)
            return new Dictionary<string, object?>();
        var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var kv in p.EnumerateObject())
            dict[kv.Name] = JsonValueReader.Read(kv.Value);
        return dict;
    }
}
