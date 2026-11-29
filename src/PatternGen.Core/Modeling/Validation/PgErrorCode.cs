namespace PatternGen.Core.Modeling.Validation;

public static class PgErrorCode
{
    public const string ModelParse = "PG0001";
    public const string UnknownPattern = "PG0002";
    public const string EntityType = "PG0003";
    public const string EntityModifier = "PG0004";
    public const string EntityName = "PG0005";
    public const string DuplicateEntity = "PG0006";
    public const string PatternKeyNotAllowed = "PG0007";
    public const string PatternKeyType = "PG0008";
    public const string PatternKeyMissing = "PG0009";
    public const string RoleTargetMissing = "PG0010";
    public const string PredicateFailed = "PG0011";
    public const string TargetMissing = "PG0012";
    public const string InvalidIdentifier = "PG0013";
    public const string InvalidOptionValue = "PG0014";
    public const string OutputPathConflict = "PG0015";
    public const string TypeAlreadyExists = "PG0016";
    public const string ScaffoldSkipped = "PG0017";
    public const string ReferenceAssembliesNotFound = "PG0018";
    public const string InvalidEntity = "PG0019";
    public const string ConstraintFailed = "PG0020";
}
