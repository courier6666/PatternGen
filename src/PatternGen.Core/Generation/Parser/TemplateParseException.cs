namespace PatternGen.Core.Generation.Parser;

public sealed class TemplateParseException : Exception
{
    public TemplateParseException(string message) : base(message) { }

    public TemplateParseException(string message, int line, int column)
        : base($"{message} (line {line}, column {column})")
    {
        Line = line;
        Column = column;
    }

    public int? Line { get; }

    public int? Column { get; }
}
