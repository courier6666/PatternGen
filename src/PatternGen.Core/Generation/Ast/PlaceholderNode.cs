namespace PatternGen.Core.Generation.Ast;

/// <summary><c>{{path}}</c>, or <c>{{helper path}}</c> when <paramref name="Helper"/> is set (see TemplateHelpers).</summary>
public sealed record PlaceholderNode(string Path, string? Helper = null) : TemplateNode;
