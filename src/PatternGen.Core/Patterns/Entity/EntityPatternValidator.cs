using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;

namespace PatternGen.Core.Patterns.Entity;

/// <summary>Checks that the target entity can be emitted as valid C#.</summary>
public sealed class EntityPatternValidator : IPatternValidator
{
    public string PatternType => EntityPatternModel.TypeName;

    public ValidationResult Validate(PatternModel model, ModelContext ctx)
    {
        var result = new ValidationResult();
        if (!ctx.TryGetEntity(model.Target, out var e))
        {
            result.Add(PgDiagnostic.Error(PgErrorCode.TargetMissing, $"Entity: '{model.Target}' is not defined in 'entities'."));
            return result;
        }

        void Fail(string message) => result.Add(PgDiagnostic.Error(PgErrorCode.InvalidEntity, $"Entity '{e.Name}': {message}"));

        if (!CSharpNames.IsIdentifier(e.Name))
            Fail("the generated type needs a simple name (no namespace); set 'namespace' on the pattern instead.");

        var isInterface = e.Type == EntityKind.Interface;
        if (isInterface && !string.IsNullOrEmpty(e.BaseClass))
            Fail($"an interface cannot have baseClass '{e.BaseClass}'; list it in 'interfaces'.");
        if (!string.IsNullOrEmpty(e.BaseClass) && !CSharpNames.IsTypeExpression(e.BaseClass))
            Fail($"baseClass '{e.BaseClass}' is not a valid type.");
        foreach (var i in e.Interfaces.Where(i => !CSharpNames.IsTypeExpression(i)))
            Fail($"interface '{i}' is not a valid type.");

        foreach (var p in e.Properties)
        {
            if (!CSharpNames.IsIdentifier(p.Name)) Fail($"property name '{p.Name}' is not a valid identifier.");
            if (!CSharpNames.IsTypeExpression(p.Type)) Fail($"property '{p.Name}' has invalid type '{p.Type}'.");
            if (isInterface && p.Modifiers.Count > 0) Fail($"interface property '{p.Name}' cannot have modifiers.");
        }

        foreach (var m in e.Methods)
        {
            if (!CSharpNames.IsIdentifier(m.Name)) Fail($"method name '{m.Name}' is not a valid identifier.");
            if (!CSharpNames.IsReturnType(m.ReturnType)) Fail($"method '{m.Name}' has invalid return type '{m.ReturnType}'.");
            foreach (var p in m.Params)
            {
                if (!CSharpNames.IsIdentifier(p.Name)) Fail($"parameter '{p.Name}' of '{m.Name}' is not a valid identifier.");
                if (!CSharpNames.IsTypeExpression(p.Type)) Fail($"parameter '{p.Name}' of '{m.Name}' has invalid type '{p.Type}'.");
            }
            if (m.Modifiers.Contains("abstract") && e.Type != EntityKind.Abstract)
                Fail($"method '{m.Name}' is abstract, so the entity must have type 'abstract'.");
            if (isInterface && m.Modifiers.Count > 0)
                Fail($"interface method '{m.Name}' cannot have modifiers.");
        }

        foreach (var a in e.Attributes.Where(a => !CSharpNames.IsTypeName(a.Type)))
            Fail($"attribute '{a.Type}' is not a valid type name.");

        return result;
    }
}
