using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Modeling.Parsing;

public sealed class ModelParseResult
{
    private ModelParseResult(ModelRoot? model, ValidationResult diagnostics)
    {
        Model = model;
        Diagnostics = diagnostics;
    }

    public ModelRoot? Model { get; }

    public ValidationResult Diagnostics { get; }

    public bool Success => Model is not null && !Diagnostics.HasErrors;

    public static ModelParseResult Ok(ModelRoot model) => new(model, ValidationResult.Success());

    public static ModelParseResult Fail(PgDiagnostic diagnostic)
        => new(null, ValidationResult.Fail(diagnostic));
}
