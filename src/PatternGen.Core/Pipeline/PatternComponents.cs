using System.Reflection;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Pipeline;

/// <summary>
/// Finds the pattern parsers and validators (public, concrete, parameterless) in the given assemblies,
/// so adding a pattern means adding classes, not registering them by hand.
/// </summary>
public static class PatternComponents
{
    public static IReadOnlyList<IPatternModelParser> Parsers(params Assembly[] assemblies)
        => Create<IPatternModelParser>(assemblies);

    public static IReadOnlyList<IPatternValidator> Validators(params Assembly[] assemblies)
        => Create<IPatternValidator>(assemblies);

    private static IReadOnlyList<T> Create<T>(Assembly[] assemblies)
    {
        var sources = assemblies.Length == 0 ? new[] { typeof(PatternComponents).Assembly } : assemblies;
        return sources
            .SelectMany(a => a.GetExportedTypes())
            .Where(t => typeof(T).IsAssignableFrom(t) && t is { IsClass: true, IsAbstract: false } && t.GetConstructor(Type.EmptyTypes) is not null)
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .Select(t => (T)Activator.CreateInstance(t)!)
            .ToList();
    }
}
