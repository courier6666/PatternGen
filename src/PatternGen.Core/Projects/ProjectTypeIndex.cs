using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using PatternGen.Core.Generation.Output;

namespace PatternGen.Core.Projects;

/// <summary>
/// The types declared by a set of source files (syntax only, no compilation), used to place generated code
/// next to existing types, to detect conflicts before Roslyn does, and to evaluate project-aware predicates.
/// </summary>
public sealed class ProjectTypeIndex
{
    private readonly List<DeclaredType> _types;
    private readonly Dictionary<string, List<DeclaredType>> _bySimpleName;

    private ProjectTypeIndex(List<DeclaredType> types)
    {
        _types = types;
        _bySimpleName = types
            .GroupBy(t => t.Name, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
    }

    public static ProjectTypeIndex Empty { get; } = new(new List<DeclaredType>());

    public IReadOnlyList<DeclaredType> Types => _types;

    public static ProjectTypeIndex Build(IEnumerable<(string Path, string Content)> sources)
    {
        var types = new List<DeclaredType>();
        foreach (var (path, content) in sources)
            types.AddRange(Scan(path, content));
        return new ProjectTypeIndex(types);
    }

    public static IReadOnlyList<DeclaredType> Scan(string path, string content)
    {
        var root = CSharpSyntaxTree.ParseText(content).GetCompilationUnitRoot();
        var generated = GeneratedFileHeader.IsPresent(content);
        var result = new List<DeclaredType>();
        Collect(root.Members, string.Empty, path, generated, result);
        return result;
    }

    /// <summary>Declarations of a type by simple name ("Order") or qualified name ("App.Models.Order").</summary>
    public IReadOnlyList<DeclaredType> Find(string name)
    {
        var simple = name.Contains('.') ? name.Substring(name.LastIndexOf('.') + 1) : name;
        if (!_bySimpleName.TryGetValue(simple, out var matches)) return Array.Empty<DeclaredType>();
        return simple.Length == name.Length
            ? matches
            : matches.Where(t => t.QualifiedName == name).ToList();
    }

    public bool Contains(string name) => Find(name).Count > 0;

    private static void Collect(
        IEnumerable<MemberDeclarationSyntax> members, string ns, string path, bool generated, List<DeclaredType> sink)
    {
        foreach (var member in members)
        {
            switch (member)
            {
                case BaseNamespaceDeclarationSyntax nsDecl:
                    var inner = ns.Length == 0 ? nsDecl.Name.ToString() : $"{ns}.{nsDecl.Name}";
                    Collect(nsDecl.Members, inner, path, generated, sink);
                    break;

                case BaseTypeDeclarationSyntax type:
                    sink.Add(new DeclaredType(
                        type.Identifier.ValueText,
                        ns,
                        type.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)),
                        path,
                        generated));
                    break;

                case DelegateDeclarationSyntax del:
                    sink.Add(new DeclaredType(del.Identifier.ValueText, ns, false, path, generated));
                    break;
            }
        }
    }
}
