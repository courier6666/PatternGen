namespace PatternGen.Core.Modeling.Validation;

public sealed class ValidationResult
{
    private readonly List<PgDiagnostic> _diagnostics = new();

    public IReadOnlyList<PgDiagnostic> Diagnostics => _diagnostics;

    public bool HasErrors => _diagnostics.Any(d => d.Severity == Contracts.DiagnosticSeverity.Error);

    public bool IsValid => !HasErrors;

    public void Add(PgDiagnostic diagnostic) => _diagnostics.Add(diagnostic);

    public void AddRange(IEnumerable<PgDiagnostic> diagnostics) => _diagnostics.AddRange(diagnostics);

    public void Merge(ValidationResult other) => _diagnostics.AddRange(other._diagnostics);

    public static ValidationResult Success() => new();

    public static ValidationResult Fail(PgDiagnostic diagnostic)
    {
        var r = new ValidationResult();
        r.Add(diagnostic);
        return r;
    }
}
