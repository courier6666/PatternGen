using System.Text.Json;

namespace PatternGen.Core.Modeling.Parsing;

internal static class JsonValueReader
{
    public static object? Read(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.String => e.GetString(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null => null,
        JsonValueKind.Number => e.TryGetInt64(out var l) ? l : e.GetDouble(),
        JsonValueKind.Array => ReadArray(e),
        JsonValueKind.Object => ReadObject(e),
        _ => null
    };

    private static List<object?> ReadArray(JsonElement e)
    {
        var list = new List<object?>(e.GetArrayLength());
        foreach (var item in e.EnumerateArray())
            list.Add(Read(item));
        return list;
    }

    private static Dictionary<string, object?> ReadObject(JsonElement e)
    {
        var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var p in e.EnumerateObject())
            dict[p.Name] = Read(p.Value);
        return dict;
    }
}
