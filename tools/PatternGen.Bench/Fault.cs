using System.Text.Json;
using PatternGen.Contracts;

namespace PatternGen.Bench;

/// <summary>
/// One seeded case: a model + project with a known mistake (or, for a valid control, none).
/// Every mistake leads to wrong or lost code if it is not caught.
/// </summary>
internal sealed record Fault(string Id, string Category, string Description, JsonElement Model, ProjectContext Context, bool IsValidControl = false)
{
    /// <summary>Generate once, add the output to the project, then generate again (a second run in the VSIX).</summary>
    public bool RegenerateOverPreviousOutput { get; init; }

    /// <summary>The model is fine; the risk is only that generation overwrites hand-written code.</summary>
    public bool OnlyHarmIsOverwrite { get; init; }
}
