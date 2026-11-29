namespace PatternGen.Core.Generation.Ast;

public sealed record LoopBlock(string Path, IReadOnlyList<TemplateNode> Body) : TemplateNode;
