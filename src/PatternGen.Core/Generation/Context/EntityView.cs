using PatternGen.Core.Modeling.Model;

namespace PatternGen.Core.Generation.Context;

/// <summary>
/// An entity as template data. Besides the raw model values it carries derived flags (isInterface,
/// isDeclarationOnly, ...) and default modifiers, so templates only need if/each, not C# rules.
/// </summary>
public static class EntityView
{
    public static Dictionary<string, object?> Create(Entity e)
    {
        var isInterface = e.Type == EntityKind.Interface;
        var isAbstract = e.Type == EntityKind.Abstract;

        var baseTypes = new List<object?>();
        if (!string.IsNullOrEmpty(e.BaseClass)) baseTypes.Add(e.BaseClass);
        baseTypes.AddRange(e.Interfaces);

        var methods = e.Methods.Select(m => Method(m, isInterface)).ToList();

        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["name"] = e.Name,
            ["kind"] = e.Type.ToString().ToLowerInvariant(),
            ["keyword"] = isInterface ? "interface" : "class",
            ["isInterface"] = isInterface,
            ["isAbstract"] = isAbstract,
            ["isClass"] = !isInterface,
            ["usings"] = e.Usings.Cast<object?>().ToList(),
            ["baseClass"] = e.BaseClass,
            ["interfaces"] = e.Interfaces.Cast<object?>().ToList(),
            ["baseTypes"] = baseTypes,
            ["properties"] = e.Properties.Select(p => Property(p, isInterface)).Cast<object?>().ToList(),
            ["methods"] = methods.Cast<object?>().ToList(),
            ["hasBehavior"] = methods.Any(m => m["isDeclarationOnly"] is false),
            ["attributes"] = e.Attributes.Select(Attribute).Cast<object?>().ToList()
        };
    }

    private static Dictionary<string, object?> Property(PropertyDef p, bool inInterface) => new(StringComparer.Ordinal)
    {
        ["name"] = p.Name,
        ["type"] = p.Type,
        ["modifiers"] = Modifiers(p.Modifiers, inInterface),
        ["isStatic"] = p.Modifiers.Contains("static")
    };

    private static Dictionary<string, object?> Method(MethodDef m, bool inInterface)
    {
        var isAbstract = m.Modifiers.Contains("abstract");
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["name"] = m.Name,
            ["returnType"] = m.ReturnType,
            ["isVoid"] = m.ReturnType == "void",
            // "async" is left to the implementation: a stub that only throws has nothing to await.
            ["modifiers"] = Modifiers(m.Modifiers.Where(x => x != "async").ToList(), inInterface),
            ["isAsync"] = m.Modifiers.Contains("async"),
            ["isAbstract"] = isAbstract,
            ["isStatic"] = m.Modifiers.Contains("static"),
            // Declared without a body: interface members and abstract methods.
            ["isDeclarationOnly"] = inInterface || isAbstract,
            ["params"] = m.Params.Select(p => (object?)new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["name"] = p.Name,
                ["type"] = p.Type
            }).ToList()
        };
    }

    private static Dictionary<string, object?> Attribute(AttributeDef a) => new(StringComparer.Ordinal)
    {
        ["type"] = a.Type,
        ["arguments"] = a.Arguments.Select(arg => (object?)new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["name"] = arg.Name,
            ["value"] = arg.Value
        }).ToList()
    };

    /// <summary>Interface members get no modifiers; class members default to public.</summary>
    private static List<object?> Modifiers(IReadOnlyList<string> declared, bool inInterface)
    {
        if (inInterface) return new List<object?>();
        var access = new[] { "public", "private", "protected", "internal" };
        var list = declared.Cast<object?>().ToList();
        if (!declared.Any(access.Contains)) list.Insert(0, "public");
        return list;
    }
}
