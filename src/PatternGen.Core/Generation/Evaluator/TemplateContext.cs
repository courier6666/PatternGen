using System.Collections;

namespace PatternGen.Core.Generation.Evaluator;

public sealed class TemplateContext
{
    private readonly IReadOnlyDictionary<string, object?> _root;
    private readonly Stack<LoopFrame> _loopFrames = new();

    public TemplateContext(IReadOnlyDictionary<string, object?> root)
    {
        _root = root;
    }

    public object? Resolve(string path)
    {
        var frame = _loopFrames.Count > 0 ? _loopFrames.Peek() : null;

        if (path == "this")
            return frame?.Item;

        if (path.StartsWith("this.", StringComparison.Ordinal))
            return Walk(frame?.Item, path.Substring(5));

        // Loop metadata of the innermost loop: @index (0-based), @first, @last.
        if (path.StartsWith("@", StringComparison.Ordinal))
        {
            return frame is null ? null : path switch
            {
                "@index" => frame.Index,
                "@first" => frame.Index == 0,
                "@last" => frame.Count is { } count && frame.Index == count - 1,
                _ => null
            };
        }

        return Walk(_root, path);
    }

    public bool IsTruthy(string path) => IsTruthyValue(Resolve(path));

    public IEnumerable<object?> ResolveEnumerable(string path)
    {
        var value = Resolve(path);
        return value switch
        {
            null => Array.Empty<object?>(),
            string => Array.Empty<object?>(),
            IEnumerable<object?> typed => typed,
            IEnumerable raw => Cast(raw),
            _ => Array.Empty<object?>()
        };
    }

    public void PushLoopFrame(object? item) => _loopFrames.Push(new LoopFrame(item, 0, null));

    public void PushLoopFrame(object? item, int index, int? count) => _loopFrames.Push(new LoopFrame(item, index, count));

    public void PopLoopFrame() => _loopFrames.Pop();

    private static object? Walk(object? current, string path)
    {
        if (current is null || string.IsNullOrEmpty(path)) return current;
        foreach (var segment in path.Split('.'))
        {
            if (current is IReadOnlyDictionary<string, object?> dict && dict.TryGetValue(segment, out var next))
                current = next;
            else if (current is IDictionary<string, object?> wd && wd.TryGetValue(segment, out var next2))
                current = next2;
            else
                return null;
            if (current is null) return null;
        }
        return current;
    }

    private static IEnumerable<object?> Cast(IEnumerable raw)
    {
        foreach (var item in raw) yield return item;
    }

    private static bool IsTruthyValue(object? value) => value switch
    {
        null => false,
        bool b => b,
        string s => s.Length > 0,
        int i => i != 0,
        long l => l != 0,
        double d => d != 0,
        IReadOnlyCollection<object?> coll => coll.Count > 0,
        ICollection coll => coll.Count > 0,
        IEnumerable e => HasAny(e),
        _ => true
    };

    private static bool HasAny(IEnumerable e)
    {
        foreach (var _ in e) return true;
        return false;
    }

    private sealed record LoopFrame(object? Item, int Index, int? Count);
}
