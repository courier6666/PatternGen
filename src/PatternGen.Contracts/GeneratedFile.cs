namespace PatternGen.Contracts;

public sealed record GeneratedFile
{
    public string RelativePath { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    /// <summary>Pattern type that produced the file, e.g. "Observer".</summary>
    public string? Pattern { get; init; }

    /// <summary>
    /// A scaffold is a starting point the user owns: write it only if the file does not exist yet,
    /// never overwrite it. Non-scaffold files are regenerated (overwritten) every time.
    /// </summary>
    public bool Scaffold { get; init; }
}
