using Microsoft.CodeAnalysis.CSharp;

namespace PatternGen.Core.Modeling.Validation;

/// <summary>Checks that names from the model can be emitted as C# without producing invalid code.</summary>
public static class CSharpNames
{
    /// <summary>A simple identifier that is not a reserved keyword: <c>Notify</c>, <c>_items</c>.</summary>
    public static bool IsIdentifier(string? name)
        => !string.IsNullOrEmpty(name)
           && SyntaxFacts.IsValidIdentifier(name)
           && SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None;

    /// <summary>A type name as written in a declaration or reference: <c>Order</c>, <c>App.Models.Order</c>.</summary>
    public static bool IsTypeName(string? name)
        => !string.IsNullOrEmpty(name) && name.Split('.').All(IsIdentifier);

    /// <summary>
    /// A type expression as used in a member signature: <c>decimal</c>, <c>List&lt;Order&gt;</c>, <c>int[]</c>, <c>string?</c>.
    /// Parsed by Roslyn, so anything it accepts as a type is accepted.
    /// </summary>
    public static bool IsTypeExpression(string? type)
    {
        if (string.IsNullOrWhiteSpace(type)) return false;
        var parsed = SyntaxFactory.ParseTypeName(type, consumeFullText: true);
        return !parsed.ContainsDiagnostics && !parsed.IsMissing;
    }

    /// <summary>A method return type: any type expression, or <c>void</c>.</summary>
    public static bool IsReturnType(string? type) => type == "void" || IsTypeExpression(type);
}
