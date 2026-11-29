using System.Text.Json;
using PatternGen.Contracts;

namespace PatternGen.Bench;

/// <summary>
/// The seeded mistakes for the fault-injection comparison. Each one is a realistic slip when writing a model,
/// or a mismatch between the model and the project it is generated into.
/// </summary>
internal static class FaultCatalog
{
    private const string Order = "namespace Shop; public partial class Order { }";

    public static IReadOnlyList<Fault> All() => new[]
    {
        // ---- Names and option values that end up in C# ----
        F("N1", "naming", "Observer notifyMethod with a space ('notify me')", Observer(options: """ "notifyMethod": "notify me" """)),
        F("N2", "naming", "Observer notifyMethod is a C# keyword ('class')", Observer(options: """ "notifyMethod": "class" """)),
        F("N3", "naming", "Observer role names a type with a space ('IOrder Observer')", Observer(observer: "IOrder Observer")),
        F("N4", "naming", "Strategy method name with parentheses ('Execute()')", Strategy(options: """ "strategyMethod": "Execute()" """)),
        F("N5", "naming", "Factory method name starting with a digit ('123Create')", Factory(options: """ "factoryMethod": "123Create" """)),
        F("N6", "naming", "Builder build method with a space ('Build Now')", Builder(options: """ "buildMethod": "Build Now" """)),
        F("N7", "naming", "Composite operation clashes with the generated Children property", Composite(options: """ "operationMethod": "Children" """)),
        F("N8", "naming", "Observer collection without Add/Remove ('LinkedList')", Observer(options: """ "collectionType": "LinkedList" """)),
        F("N9", "naming", "Observer collection with the wrong arity ('Dictionary')", Observer(options: """ "collectionType": "Dictionary" """)),
        F("N10", "naming", "Strategy return type is not a type ('decimal amount')", Strategy(options: """ "strategyReturnType": "decimal amount" """)),
        F("N11", "naming", "Strategy parameter without a type ('amount')", Strategy(options: """ "strategyParameters": [ "amount" ] """)),
        F("N12", "naming", "Concrete observer reuses the subject's name ('Order')", Observer(concrete: """ "Order" """)),

        // ---- The model contradicts the pattern ----
        F("S1", "specification", "Observer subject declared as an interface", Observer(subjectType: "interface")),
        F("S2", "specification", "Factory Method product declared as a class", Factory(productType: "class")),
        F("S3", "specification", "Builder declared as an interface", Builder(builderType: "interface")),
        F("S4", "specification", "Composite leaf and composite are the same type", Composite(leaf: "Node", composite: "Node")),
        F("S5", "specification", "Entity: abstract method in a non-abstract class", Entity("""{ "name": "Invoice", "type": "class", "methods": [ { "name": "Total", "returnType": "decimal", "modifiers": [ "public", "abstract" ] } ] }""")),
        F("S6", "specification", "Entity: property type with a typo ('dec imal')", Entity("""{ "name": "Invoice", "type": "class", "properties": [ { "name": "Total", "type": "dec imal", "modifiers": [ "public" ] } ] }""")),
        F("S7", "specification", "Entity: interface with a base class", Entity("""{ "name": "IInvoice", "type": "interface", "baseClass": "Document" }"""),
            Ctx(("Document.cs", "namespace Shop; public class Document { }"))),

        // ---- The model does not match the project ----
        F("P1", "project", "Subject misspelt ('Ordr'); subjectMustExist is on", Observer(subject: "Ordr", constraints: """ "subjectMustExist": true """)),
        F("P2", "project", "Strategy context misspelt ('Cart' for ShoppingCart); contextMustExist is on",
            Strategy(context: "Cart", constraints: """ "contextMustExist": true """), Ctx(("ShoppingCart.cs", "namespace Shop; public partial class ShoppingCart { }"))),
        F("P3", "project", "Generated observer interface already exists in the project",
            Observer(), Ctx(("Models/Order.cs", Order), ("Contracts/IOrderObserver.cs", "namespace Shop; public interface IOrderObserver { void Update(object o); }"))),
        F("P4", "project", "Two subjects share one observer interface with different signatures (typedUpdate)", TwoTypedObservers()),
        F("P5", "project", "Scaffold for a class the user already wrote (AuditLog.cs is hand-written)",
            Observer(concrete: """ "AuditLog" """),
            Ctx(("Models/Order.cs", Order), ("AuditLog.cs", "namespace Shop; public sealed class AuditLog : IOrderObserver { public void Update(object o) { System.Console.WriteLine(\"audited\"); } }")))
            with { OnlyHarmIsOverwrite = true },
        F("P6", "project", "Hand-written code implements an observer interface the model no longer generates",
            Observer(), Ctx(("Models/Order.cs", Order), ("PriceAlert.cs", "namespace Shop; public sealed class PriceAlert : IPriceObserver { }"))),
        F("P7", "project", "Builder product has no parameterless constructor",
            Builder(), Ctx(("House.cs", "namespace Shop; public class House { public House(int floors) { } }"))),

        // ---- The generated code does not fit the project's build ----
        F("V1", "verification", "Entity uses System.Text.Json in a .NET Framework 4.7.2 project",
            Entity("""{ "name": "Invoice", "type": "class", "properties": [ { "name": "Raw", "type": "System.Text.Json.JsonDocument", "modifiers": [ "public" ] } ] }"""),
            Ctx(new[] { ("Models/Order.cs", Order) }, tfm: "net472", langVersion: "latest")),
        F("V2", "verification", "Project uses C# 7.3; generated code needs C# 10 (file-scoped namespace)",
            Observer(), Ctx(new[] { ("Models/Order.cs", "namespace Shop { public partial class Order { } }") }, langVersion: "7.3")),
        F("V3", "verification", "Generated interface uses an ASP.NET Core type the project does not reference",
            Factory(productEntity: """{ "name": "IDocument", "type": "interface", "methods": [ { "name": "Render", "returnType": "void", "params": [ { "name": "context", "type": "Microsoft.AspNetCore.Http.HttpContext" } ] } ] }""")),

        // ---- Valid controls: correct models that must be accepted ----
        V("OK1", "Plain Observer into a simple project", Observer(), Ctx(("Models/Order.cs", Order))),
        V("OK2", "Project relies on SDK implicit usings (List<T> without a using)",
            Observer(), Ctx(new[] { ("Models/Order.cs", "namespace Shop; public partial class Order { public List<int> Lines { get; } = new(); }") }, implicitUsings: true)),
        V("OK3", "Console project with top-level statements",
            Observer(), Ctx(new[] { ("Models/Order.cs", Order), ("Program.cs", "new Shop.Order().Notify();") }, outputType: "Exe")),
        V("OK4", "Regeneration: the project already contains the previous output", Observer(), Ctx(("Models/Order.cs", Order))) with { RegenerateOverPreviousOutput = true },
    };

    // ---- builders ----

    private static Fault F(string id, string category, string description, string model, ProjectContext? context = null)
        => new(id, category, description, JsonDocument.Parse(model).RootElement.Clone(), context ?? Ctx(("Models/Order.cs", Order)));

    private static Fault V(string id, string description, string model, ProjectContext context)
        => new(id, "valid", description, JsonDocument.Parse(model).RootElement.Clone(), context, IsValidControl: true);

    private static ProjectContext Ctx(params (string Path, string Content)[] sources) => Ctx(sources, tfm: "net8.0");

    private static ProjectContext Ctx(
        (string Path, string Content)[] sources, string tfm = "net8.0", string? langVersion = null,
        bool implicitUsings = false, string outputType = "Library") => new()
    {
        ProjectName = "Shop",
        RootNamespace = "Shop",
        TargetFramework = tfm,
        LangVersion = langVersion,
        ImplicitUsings = implicitUsings,
        OutputType = outputType,
        SourceFiles = sources.Select(s => new SourceFileDto { Path = s.Path, Content = s.Content }).ToList()
    };

    private static string Observer(
        string subject = "Order", string observer = "IOrderObserver", string subjectType = "class",
        string concrete = """ "Mailer" """, string options = "", string constraints = "") => $$"""
        {
          "entities": [ { "name": "{{subject}}", "type": "{{subjectType}}" }, { "name": "{{observer}}", "type": "interface" } ],
          "patterns": [ {
            "pattern": "Observer", "target": "{{subject}}",
            "roles": { "subject": "{{subject}}", "observer": "{{observer}}", "concreteObservers": [ {{concrete}} ] },
            "options": { {{options}} },
            "constraints": { {{constraints}} }
          } ]
        }
        """;

    private static string Strategy(string context = "ShoppingCart", string options = "", string constraints = "") => $$"""
        {
          "entities": [ { "name": "{{context}}", "type": "class" }, { "name": "IPricing", "type": "interface" } ],
          "patterns": [ {
            "pattern": "Strategy", "target": "{{context}}",
            "roles": { "context": "{{context}}", "strategy": "IPricing", "concreteStrategies": [ "Discount" ] },
            "options": { {{options}} },
            "constraints": { {{constraints}} }
          } ]
        }
        """;

    private static string Factory(string options = "", string productType = "interface", string? productEntity = null) => $$"""
        {
          "entities": [ { "name": "DocumentCreator", "type": "abstract" }, {{productEntity ?? $$"""{ "name": "IDocument", "type": "{{productType}}" }"""}} ],
          "patterns": [ {
            "pattern": "FactoryMethod", "target": "DocumentCreator",
            "roles": { "creator": "DocumentCreator", "product": "IDocument", "concreteCreators": [ "PdfCreator" ] },
            "options": { {{options}} }
          } ]
        }
        """;

    private static string Builder(string options = "", string builderType = "class") => $$"""
        {
          "entities": [ { "name": "House", "type": "class" }, { "name": "HouseBuilder", "type": "{{builderType}}" } ],
          "patterns": [ { "pattern": "Builder", "target": "House", "roles": { "product": "House", "builder": "HouseBuilder" }, "options": { {{options}} } } ]
        }
        """;

    private static string Composite(string leaf = "FileNode", string composite = "Folder", string options = "") => $$"""
        {
          "entities": [ { "name": "INode", "type": "interface" }, { "name": "{{leaf}}", "type": "class" }{{(leaf == composite ? "" : $$""", { "name": "{{composite}}", "type": "class" }""")}} ],
          "patterns": [ {
            "pattern": "Composite", "target": "INode",
            "roles": { "component": "INode", "leaf": "{{leaf}}", "composite": "{{composite}}" },
            "options": { {{options}} }
          } ]
        }
        """;

    private static string Entity(string entity) => $$"""
        { "entities": [ {{entity}} ], "patterns": [ { "pattern": "Entity", "target": "{{JsonDocument.Parse(entity).RootElement.GetProperty("name").GetString()}}" } ] }
        """;

    private static string TwoTypedObservers() => """
        {
          "entities": [ { "name": "Order", "type": "class" }, { "name": "Customer", "type": "class" }, { "name": "IObserver", "type": "interface" } ],
          "patterns": [
            { "pattern": "Observer", "target": "Order", "roles": { "subject": "Order", "observer": "IObserver" }, "options": { "typedUpdate": true } },
            { "pattern": "Observer", "target": "Customer", "roles": { "subject": "Customer", "observer": "IObserver" }, "options": { "typedUpdate": true } }
          ]
        }
        """;
}
