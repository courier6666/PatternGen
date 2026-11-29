namespace PatternGen.Core.Projects;

/// <summary>A namespace-level type declaration found in a source file.</summary>
public sealed record DeclaredType(string Name, string Namespace, bool IsPartial, string Path, bool IsGeneratedByPatternGen)
{
    public string QualifiedName => Namespace.Length == 0 ? Name : $"{Namespace}.{Name}";
}
