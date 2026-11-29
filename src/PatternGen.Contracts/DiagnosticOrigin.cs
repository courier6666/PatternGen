namespace PatternGen.Contracts;

/// <summary>Values of <see cref="DiagnosticDto.Origin"/>.</summary>
public static class DiagnosticOrigin
{
    /// <summary>The JSON model or the pattern specification (PG diagnostics).</summary>
    public const string Model = "model";

    /// <summary>A file produced by the generator.</summary>
    public const string Generated = "generated";

    /// <summary>A source file of the user's project.</summary>
    public const string Project = "project";

    /// <summary>The compilation as a whole (no file), e.g. a missing reference.</summary>
    public const string Compilation = "compilation";
}
