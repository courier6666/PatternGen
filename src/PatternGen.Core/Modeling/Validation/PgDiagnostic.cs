using PatternGen.Contracts;

namespace PatternGen.Core.Modeling.Validation;

public sealed record PgDiagnostic
{
    public DiagnosticSeverity Severity { get; init; } = DiagnosticSeverity.Error;

    public string Id { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string? Path { get; init; }

    public string Origin { get; init; } = DiagnosticOrigin.Model;

    public DiagnosticDto ToDto() => new()
    {
        Severity = Severity,
        Id = Id,
        Message = Message,
        File = Path,
        Origin = Origin
    };

    public static PgDiagnostic Error(string id, string message, string? path = null)
        => new() { Severity = DiagnosticSeverity.Error, Id = id, Message = message, Path = path };

    public static PgDiagnostic Warning(string id, string message, string? path = null)
        => new() { Severity = DiagnosticSeverity.Warning, Id = id, Message = message, Path = path };

    public static PgDiagnostic Info(string id, string message, string? path = null)
        => new() { Severity = DiagnosticSeverity.Info, Id = id, Message = message, Path = path };
}
