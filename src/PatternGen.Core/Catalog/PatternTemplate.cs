using PatternGen.Core.Generation.Ast;

namespace PatternGen.Core.Catalog;

public sealed record PatternTemplate
{
    public string File { get; init; } = string.Empty;

    public TemplateTree Body { get; init; } = new(Array.Empty<TemplateNode>());

    public TemplateTree OutputPath { get; init; } = new(Array.Empty<TemplateNode>());

    /// <summary>
    /// Optional context path of a collection. The template then produces one file per element,
    /// with <c>{{this}}</c> bound to the element in both the output path and the body.
    /// </summary>
    public string? Foreach { get; init; }

    /// <summary>Optional context path; the template produces no file when the value is falsy.</summary>
    public string? When { get; init; }

    /// <summary>The file is a user-owned starting point: written once, never overwritten.</summary>
    public bool Scaffold { get; init; }
}
