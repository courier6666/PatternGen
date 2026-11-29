namespace PatternGen.Core.Generation.Ast;

/// <summary><c>{{#if path}}</c>, or <c>{{#unless path}}</c> when <paramref name="Negate"/> is true.</summary>
public sealed record IfBlock(string Path, IReadOnlyList<TemplateNode> Body, bool Negate = false) : TemplateNode;
