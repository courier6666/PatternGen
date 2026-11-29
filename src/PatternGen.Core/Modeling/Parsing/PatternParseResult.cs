using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Modeling.Parsing;

public sealed class PatternParseResult
{
    private PatternParseResult(PatternModel? model, ValidationResult diagnostics)
    {
        Model = model;
        Diagnostics = diagnostics;
    }

    public PatternModel? Model { get; }

    public ValidationResult Diagnostics { get; }

    public bool Success => Model is not null && !Diagnostics.HasErrors;

    public static PatternParseResult Ok(PatternModel model) => new(model, ValidationResult.Success());

    public static PatternParseResult Fail(PgDiagnostic diagnostic)
        => new(null, ValidationResult.Fail(diagnostic));

    public static PatternParseResult Fail(ValidationResult diagnostics) => new(null, diagnostics);
}
