using System.Text.Json.Nodes;

namespace PatternGen.Core.Catalog;

/// <summary>
/// Builds a JSON Schema (draft-07, which Visual Studio's JSON editor supports) for the model from the template
/// catalog: completion and validation for pattern names and each pattern's roles, options and constraints.
/// Types in pattern.json map as: string → string, bool → boolean, number → number,
/// set&lt;string&gt; → array of strings, enum:A|B → string enum.
/// </summary>
public static class ModelSchemaBuilder
{
    public static JsonObject Build(ITemplateCatalog catalog)
    {
        var manifests = catalog.GetPatternTypes()
            .Select(t => catalog.TryGet(t, out var m) ? m : null)
            .OfType<PatternManifest>()
            .ToList();

        var definitions = new JsonObject
        {
            ["entity"] = Entity(),
            ["stringList"] = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string" } }
        };

        var dispatch = new JsonArray();
        foreach (var m in manifests)
        {
            definitions[$"pattern.{m.PatternType}"] = Pattern(m);
            dispatch.Add(new JsonObject
            {
                ["if"] = new JsonObject
                {
                    ["properties"] = new JsonObject { ["pattern"] = new JsonObject { ["const"] = m.PatternType } },
                    ["required"] = new JsonArray("pattern")
                },
                ["then"] = new JsonObject { ["$ref"] = $"#/definitions/pattern.{m.PatternType}" }
            });
        }

        return new JsonObject
        {
            ["$schema"] = "http://json-schema.org/draft-07/schema#",
            ["$id"] = "https://patterngen.local/model.schema.json",
            ["title"] = "PatternGen model",
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["properties"] = new JsonObject
            {
                ["$schema"] = new JsonObject { ["type"] = "string" },
                ["namespace"] = new JsonObject { ["type"] = "string", ["description"] = "Namespace for all generated code; \"\" = global. Omit to infer it." },
                ["usings"] = Ref("stringList"),
                ["entities"] = new JsonObject { ["type"] = "array", ["items"] = Ref("entity") },
                ["patterns"] = new JsonObject
                {
                    ["type"] = "array",
                    ["items"] = new JsonObject
                    {
                        ["type"] = "object",
                        ["required"] = new JsonArray("pattern"),
                        ["properties"] = new JsonObject
                        {
                            ["pattern"] = new JsonObject
                            {
                                ["description"] = "Pattern type from the template catalog.",
                                ["enum"] = new JsonArray(manifests.Select(m => (JsonNode?)JsonValue.Create(m.PatternType)).ToArray())
                            }
                        },
                        ["allOf"] = dispatch
                    }
                }
            },
            ["definitions"] = definitions
        };
    }

    private static JsonObject Pattern(PatternManifest m) => new()
    {
        ["type"] = "object",
        ["description"] = m.Description,
        ["additionalProperties"] = false,
        ["required"] = new JsonArray("pattern", "target"),
        ["properties"] = new JsonObject
        {
            ["pattern"] = new JsonObject { ["const"] = m.PatternType },
            ["target"] = new JsonObject { ["type"] = "string", ["description"] = "Name of an entity in 'entities'." },
            ["namespace"] = new JsonObject { ["type"] = "string" },
            ["usings"] = Ref("stringList"),
            ["roles"] = Section(m.RoleSchema, m.RequiredRoles),
            ["options"] = Section(m.OptionSchema, Array.Empty<string>()),
            ["constraints"] = Section(m.ConstraintSchema, Array.Empty<string>())
        }
    };

    private static JsonObject Section(IReadOnlyDictionary<string, string> schema, IReadOnlyList<string> required)
    {
        var props = new JsonObject();
        foreach (var (key, type) in schema)
            props[key] = TypeOf(type);

        var section = new JsonObject { ["type"] = "object", ["additionalProperties"] = false, ["properties"] = props };
        if (required.Count > 0)
            section["required"] = new JsonArray(required.Select(r => (JsonNode?)JsonValue.Create(r)).ToArray());
        return section;
    }

    private static JsonObject TypeOf(string type)
    {
        if (type.StartsWith("enum:", StringComparison.Ordinal))
        {
            var values = type.Substring(5).Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return new JsonObject
            {
                ["type"] = "string",
                ["enum"] = new JsonArray(values.Select(v => (JsonNode?)JsonValue.Create(v)).ToArray())
            };
        }

        return type switch
        {
            "bool" => new JsonObject { ["type"] = "boolean" },
            "number" => new JsonObject { ["type"] = "number" },
            "set<string>" => Ref("stringList"),
            _ => new JsonObject { ["type"] = "string" }
        };
    }

    private static JsonObject Entity()
    {
        var modifiers = new JsonArray("public", "private", "protected", "internal", "static", "virtual", "abstract");
        var methodModifiers = new JsonArray("public", "private", "protected", "internal", "static", "virtual", "abstract", "async");
        var param = new JsonObject
        {
            ["type"] = "object",
            ["required"] = new JsonArray("name", "type"),
            ["properties"] = new JsonObject { ["name"] = Str(), ["type"] = Str() }
        };

        return new JsonObject
        {
            ["type"] = "object",
            ["required"] = new JsonArray("name"),
            ["additionalProperties"] = false,
            ["properties"] = new JsonObject
            {
                ["name"] = Str(),
                ["type"] = new JsonObject { ["enum"] = new JsonArray("class", "interface", "abstract") },
                ["usings"] = Ref("stringList"),
                ["baseClass"] = new JsonObject { ["type"] = new JsonArray("string", "null") },
                ["interfaces"] = Ref("stringList"),
                ["properties"] = new JsonObject
                {
                    ["type"] = "array",
                    ["items"] = new JsonObject
                    {
                        ["type"] = "object",
                        ["required"] = new JsonArray("name", "type"),
                        ["properties"] = new JsonObject
                        {
                            ["name"] = Str(),
                            ["type"] = Str(),
                            ["modifiers"] = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["enum"] = modifiers } }
                        }
                    }
                },
                ["methods"] = new JsonObject
                {
                    ["type"] = "array",
                    ["items"] = new JsonObject
                    {
                        ["type"] = "object",
                        ["required"] = new JsonArray("name"),
                        ["properties"] = new JsonObject
                        {
                            ["name"] = Str(),
                            ["returnType"] = Str(),
                            ["params"] = new JsonObject { ["type"] = "array", ["items"] = param },
                            ["modifiers"] = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["enum"] = methodModifiers } }
                        }
                    }
                },
                ["attributes"] = new JsonObject
                {
                    ["type"] = "array",
                    ["items"] = new JsonObject
                    {
                        ["type"] = "object",
                        ["required"] = new JsonArray("type"),
                        ["properties"] = new JsonObject
                        {
                            ["type"] = Str(),
                            ["arguments"] = new JsonObject
                            {
                                ["type"] = "array",
                                ["items"] = new JsonObject
                                {
                                    ["type"] = "object",
                                    ["properties"] = new JsonObject
                                    {
                                        ["name"] = Str(),
                                        ["value"] = new JsonObject { ["type"] = new JsonArray("string", "number", "boolean") }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        };
    }

    private static JsonObject Str() => new() { ["type"] = "string" };

    private static JsonObject Ref(string name) => new() { ["$ref"] = $"#/definitions/{name}" };
}
