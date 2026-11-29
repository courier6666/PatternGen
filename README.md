# PatternGen: Model-Driven Template-Based C# Code Generation

A Visual Studio 2022 extension (C#) plus an ASP.NET Minimal API backend. Source: the dissertation *"Method of model-driven template-based code generation"* (Yuriy Popovych). Persistent rules for the coding agent are in `CLAUDE.md`.

The user supplies a **JSON model** of entities and the OOP design patterns to apply. The backend generates C# from code templates and verifies the result with Roslyn against the target project's context. The extension then writes the verified files into the solution.

Items marked **(proposal)** are not fixed by the dissertation. Use the proposed default and note it in your summary.

---

## 1. Goal and non-goals

**Goal:** `JSON model + project context → verified C# files (or diagnostics)`.

**Non-goals:** languages other than C#; proving runtime correctness (Roslyn checks syntax and semantics only); hand-editing generated files (regeneration overwrites them).

---

## 2. Architecture

```
FRONTEND  PatternGen.Vsix (VS 2022, C#)
  UI: model input · project-context collector · preview panel · diagnostics panel
  Writer: adds verified files to the project
        │  POST /api/generate { model, projectContext }        ▲ { files | diagnostics }
        ▼                                                      │
CORE (hosted by PatternGen.Api, ASP.NET Minimal API)
  1 Modeling      parse + validate JSON model (universal predicates)
  2 Catalog       pattern type → code templates (discovered from /templates)
  3 Generation    recursive G(x, Ctx) over template AST → files
  4 Verification  Roslyn compilation with project context → diagnostics
```

Constraints:

- Core is IDE-independent and does not reference VS/VSIX/ASP.NET assemblies.
- Each Core stage is an interface; stages are replaceable and composable in `GenerationPipeline`.
- The frontend sends the project context (existing source, references) because the backend cannot see the user's solution.

---

## 3. Tech stack

| Area | Choice |
|---|---|
| Core, Api, tests | .NET 8, C# 12, nullable enabled |
| Contracts | `netstandard2.0` (referenced by the VSIX) |
| Verification | `Microsoft.CodeAnalysis.CSharp` |
| API docs | `Swashbuckle.AspNetCore` (dev only) |
| Tests | xUnit, `Microsoft.AspNetCore.Mvc.Testing` |
| VSIX | `Microsoft.VisualStudio.SDK`, `Microsoft.VSSDK.BuildTools`; optional `CommunityToolkit.VisualStudio.VSIX` **(proposal)** |

Do not add other NuGet packages without asking.

---

## 4. Repository layout

Create exactly this structure.

```
PatternGen.sln
CLAUDE.md
README.md
src/
  PatternGen.Contracts/        DTOs: GenerateRequest/Response, ProjectContext, GeneratedFile, DiagnosticDto
  PatternGen.Core/
    Modeling/
      Model/                   ModelRoot, Entity, PropertyDef, MethodDef, ParamDef, AttributeDef, PatternSpec
      Parsing/                 JSON → ModelRoot; dictionary → per-pattern model (IPatternModelParser)
      Validation/              IPredicate, predicate registry, IPatternValidator
    Catalog/                   ITemplateCatalog, FileSystemTemplateCatalog, PatternManifest
    Generation/
      Ast/                     TextBlock, Placeholder, IfBlock, LoopBlock, NestedTemplate
      Parser/                  template text → AST
      Evaluator/               G(x, Ctx)
    Verification/              IStaticVerifier, RoslynStaticVerifier
    Pipeline/                  GenerationPipeline, stage interfaces, PipelineResult
  PatternGen.Api/              Program.cs, Endpoints/
  PatternGen.Vsix/             see §6
templates/
  Observer/                    pattern.json, *.cs.tpl (also FactoryMethod, Strategy, Builder, Composite, Entity)
schemas/
  model.schema.json            JSON Schema of the model (copy of GET /api/schema; a test keeps it in sync)
tools/
  PatternGen.Bench/            model size vs. output size and pipeline time over all samples
samples/
  order-observer.model.json
  order-observer.request.json
  <Pattern>/NN-*.request.json  five sample requests per pattern (see samples/README.md)
examples/
  PatternGen.SampleApp/        console app built from the samples' generated output (Generated/) plus hand-written code
tests/
  PatternGen.Core.Tests/       (Golden/ for expected output)
  PatternGen.Api.Tests/
  PatternGen.SampleApp.Tests/  runs the sample app's demos
```

---

## 5. Backend contract

### Endpoints **(proposal)**

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/generate` | Full pipeline: parse → catalog → generate → verify |
| POST | `/api/validate` | Module 1 only (fast feedback while editing the model). Optional `projectContext` enables project-aware checks |
| GET | `/api/patterns` | Pattern types discovered in the template catalog |
| GET | `/api/schema` | JSON Schema (draft-07) of the model, built from the catalog. Use as `"$schema"` for completion in VS |
| GET | `/health` | Liveness |

### `POST /api/generate`

Request:

```json
{
  "model": { "...": "ModelRoot, see §7" },
  "projectContext": {
    "projectName": "MyApp",
    "rootNamespace": "MyApp",
    "targetFramework": "net8.0",
    "sourceFiles": [ { "path": "Models/Order.cs", "content": "..." } ],
    "references": [ "C:/Users/me/.nuget/packages/newtonsoft.json/13.0.3/lib/net6.0/Newtonsoft.Json.dll" ],
    "projectReferences": [ "MyApp.Domain" ],
    "outputType": "Library",
    "nullable": "enable",
    "langVersion": "12",
    "implicitUsings": true,
    "globalUsings": [ "MyApp.Shared" ],
    "preprocessorSymbols": [ "DEBUG", "TRACE" ],
    "frameworkReferences": [ "Microsoft.AspNetCore.App" ]
  }
}
```

All `projectContext` fields after `targetFramework` are optional; they make verification compile the way the project's build does (§8.4). `targetFramework` accepts a short name (`net8.0`, `net472`) or a moniker (`.NETCoreApp,Version=v8.0`).

Each returned file has `relativePath`, `content`, `pattern` (the pattern that produced it) and `scaffold`:

- `scaffold: false`: regenerated code. It starts with an `// <auto-generated>` header and is overwritten on every generation.
- `scaffold: true`: a starting point the user owns (concrete observers, strategies and creators, Composite leaves, entity method bodies). Write it only if it does not exist yet; never overwrite it. The backend already omits scaffolds whose types the project declares in hand-written code (`PG0017`, info).

Each diagnostic has an `origin`: `model` (PG checks), `generated`, `project` (the user's own files) or `compilation`.

`200 OK` (verification found no errors; warnings may be present):

```json
{
  "success": true,
  "files": [ { "relativePath": "Observers/IObserver.cs", "content": "..." } ],
  "diagnostics": [ { "severity": "Warning", "id": "CS0168", "message": "...", "file": "Observers/IObserver.cs", "line": 12, "column": 5 } ]
}
```

`422 Unprocessable Entity` (model, validation or Roslyn errors; **no files returned**):

```json
{ "success": false, "files": [], "diagnostics": [ { "severity": "Error", "id": "PG0002", "message": "Role 'subject' must reference an existing entity." } ] }
```

### `Program.cs` shape

Register `ITemplateCatalog` (singleton, path from `Templates:Path`, default `templates`), `IModelProcessor`, `ICodeGenerator`, `IStaticVerifier`, `GenerationPipeline` (scoped). Map the four endpoints. Enable Swagger in Development only. End the file with `public partial class Program;` for `WebApplicationFactory`.

---

## 6. VSIX project

The VSIX project has no `dotnet new` template.

**Preferred (agent-doable):** hand-write the SDK-style files:

- `PatternGen.Vsix.csproj` targeting `net472`, referencing `Microsoft.VisualStudio.SDK` and `Microsoft.VSSDK.BuildTools`, plus a project reference to `PatternGen.Contracts`.
- `source.extension.vsixmanifest`: install target `Microsoft.VisualStudio.Community` / `Pro` / `Enterprise`, version range `[17.0, 18.0)`; asset of type `Microsoft.VisualStudio.VsPackage`.
- `PatternGenPackage.cs`: `AsyncPackage`, background load, `[ProvideMenuResource]`, `[ProvideToolWindow]`.
- Build with `msbuild src/PatternGen.Vsix /restore` (Windows only).

If MSBuild reports it cannot build the VSIX, stop and tell the user to create the project through *File → New → Project → VSIX Project* in Visual Studio. Then continue by filling in the source files below.

Source files:

```
Commands/GenerateCommand.cs         menu: Tools → PatternGen → Generate from Model…
ToolWindows/                        ModelInput, Preview, Diagnostics
Services/ProjectContextCollector.cs VisualStudioWorkspace → ProjectContext
Services/BackendClient.cs           HttpClient wrapper for the API
Services/ProjectFileWriter.cs       writes verified files + adds them to the project
```

Flow:

1. User runs the command and pastes or loads the JSON model.
2. `ProjectContextCollector` builds the context from the active project.
3. `BackendClient` posts to `/api/generate`.
4. Success → Preview panel → on confirm, `ProjectFileWriter` writes files and adds them to the project (visible in Solution Explorer). Failure → Diagnostics panel, nothing written.

Backend lifecycle **(proposal)**: the extension launches `PatternGen.Api` on a free localhost port and stops it on exit; also support a configurable base URL in the options page.

---

## 7. Formal model

Model `M = (E, P, U)`: entities, patterns, global usings. Optional `namespace` at model level and per pattern sets where generated code goes (`""` = global namespace); otherwise the namespace is inferred: the namespace in which the project already declares the pattern's target, else `projectContext.rootNamespace`.

### 7.1 Entity `e = (Ne, Ue, Te, Pe, Me, Be, Ie, Ae)`

An existing entity can be referenced as `e = (Ne, Ue)`.

| Symbol | JSON | Type |
|---|---|---|
| Ne | `name` | string (may include namespace) |
| Ue | `usings` | string[] |
| Te | `type` | `class` \| `interface` \| `abstract` |
| Pe | `properties` | `{ name, type, modifiers[] }[]`; modifiers ⊆ {public, private, protected, internal, static, virtual, abstract} |
| Me | `methods` | `{ modifiers[], name, params[{name,type}], returnType }[]`; modifiers also allow `async` |
| Be | `baseClass` | string \| null |
| Ie | `interfaces` | string[] |
| Ae | `attributes` | `{ type, arguments[{name,value}] }[]`; value is string or number |

### 7.2 Pattern `p = (Tp, Target, Rp, Op, Cp, Up)`

| Symbol | JSON | Meaning |
|---|---|---|
| Tp | `pattern` | pattern type; set of valid values comes **dynamically** from the catalog |
| Target | `target` | name of an entity in E |
| Rp | `roles` | key → string \| number \| set |
| Op | `options` | key → string \| number \| bool \| set ("how to generate") |
| Cp | `constraints` | key → string \| number \| bool \| set; become validation predicates |
| Up | `usings` | string[] |

Roles, options and constraints are dictionaries at the JSON boundary because their shape varies per pattern. They are then parsed and validated into a pattern-specific internal model.

### 7.3 Sample (`samples/order-observer.model.json`)

```json
{
  "usings": [ "System" ],
  "entities": [
    {
      "name": "Order", "type": "class",
      "properties": [
        { "name": "Id", "type": "Guid", "modifiers": [ "public" ] },
        { "name": "Total", "type": "decimal", "modifiers": [ "public" ] }
      ],
      "methods": [ { "name": "Calculate", "returnType": "decimal", "params": [], "modifiers": [] } ],
      "interfaces": [ "IEntity" ],
      "attributes": [ { "type": "Serializable", "arguments": [] } ]
    },
    {
      "name": "IGameService", "type": "interface",
      "methods": [ { "name": "StartGame", "returnType": "void", "params": [ { "name": "gameId", "type": "Guid" } ], "modifiers": [] } ]
    }
  ],
  "patterns": [
    {
      "pattern": "Observer", "target": "Order",
      "roles": { "subject": "Order", "observer": "IObserver", "concreteObservers": [ "LoggerObserver", "EmailNotifier" ] },
      "options": { "notifyMethod": "Notify", "collectionType": "List" },
      "constraints": { "mustHaveSubscribe": true, "mustHaveUnsubscribe": true },
      "usings": [ "System", "System.Collections.Generic" ]
    }
  ]
}
```

---

## 8. Module specifications

### 8.1 Modeling: parse and validate

Algorithm:

1. Deserialize JSON → `ModelRoot`; take `E` and `P`.
2. For each `p ∈ P`: read `Tp`. Fail with an error if it is missing or unknown to the catalog.
3. Create the pattern-specific model; read the dictionaries `Rp`, `Op`, `Cp`.
4. **Parse:** for each `(key, value)` call `Map(key, value, model)`.
5. **Validate in order, stopping at the first failure:** roles → options → constraints. Each check: key ∈ allowed set for this pattern, value type matches.
6. Evaluate the pattern's specification, a combination of universal predicates over roles and entities.

Universal predicate vocabulary: `IsClass`, `IsInterface`, `HasMethod`, `HasField`, `Implements`, `NotSame`, `ExistsInProject` (the type is declared in a hand-written project file; holds when no project context is given). Predicates are registered in a registry, and adding one must not require changing the validation process.

Constraints become predicates through `constraintChecks` in `pattern.json`: when a constraint is `true`, its checks must hold (`PG0020` otherwise). Example: Observer's `subjectMustExist` → `ExistsInProject(subject)`, which catches a misspelt subject that would otherwise silently create a new, empty partial class.

Each pattern also has an `IPatternValidator` that checks what ends up in C#: role values are type names, method/property options are identifiers and not keywords, option values do not collide with generated members, collection types support `Add`/`Remove`, return and parameter types parse. Parsers and validators are discovered by reflection (`PatternComponents`), so a new pattern needs no registration.

```csharp
public interface IPredicate { string Name { get; } bool Evaluate(PredicateContext ctx, IReadOnlyList<object> args); }
public interface IPatternModelParser { string PatternType { get; } PatternModel Parse(PatternSpec spec); }
public interface IPatternValidator { string PatternType { get; } ValidationResult Validate(PatternModel model, ModelContext ctx); }
```

### 8.2 Catalog

`FileSystemTemplateCatalog` scans `templates/` at startup. Each pattern folder has a `pattern.json` and one or more `.cs.tpl` files. One top-level template produces one output file.

`pattern.json` **(proposal)**:

```json
{
  "pattern": "Observer",
  "description": "A subject notifies registered observers when it changes.",
  "roles": { "subject": "string", "observer": "string", "concreteObservers": "set<string>" },
  "required": [ "subject", "observer" ],
  "options": { "notifyMethod": "string", "collectionType": "enum:List|HashSet|Collection|ObservableCollection", "typedUpdate": "bool" },
  "constraints": { "mustHaveSubscribe": "bool", "mustHaveUnsubscribe": "bool", "subjectMustExist": "bool" },
  "specification": [ "IsClass(subject)", "IsInterface(observer)", "NotSame(subject, observer)" ],
  "constraintChecks": { "subjectMustExist": [ "ExistsInProject(subject)" ] },
  "templates": [
    { "file": "Subject.cs.tpl", "output": "{{roles.subject}}.Observable.cs" },
    { "file": "Observer.cs.tpl", "output": "{{roles.observer}}.cs" },
    { "file": "ConcreteObserver.cs.tpl", "output": "{{this}}.cs", "foreach": "roles.concreteObservers", "scaffold": true }
  ]
}
```

Key types: `string`, `bool`, `number`, `set<string>`, `enum:A|B`. `description`, `required` and the types feed `/api/schema`.

Template entries:

| Field | Meaning |
|---|---|
| `file`, `output` | template and output path (the path is itself a template) |
| `foreach` | context path of a collection: one file per element, `{{this}}` bound to it |
| `when` | context path: no file when the value is falsy |
| `scaffold` | the file is a user-owned starting point (§5) |

Patterns: Observer, FactoryMethod, Strategy, Builder, Composite, and Entity. Entity generates the target entity itself: attributes, base types, properties (`setter`: `set`/`init`/`none`), interface and abstract method signatures; method bodies go to a `<Name>.Behavior.cs` scaffold.

Options added beyond the dissertation's examples: Observer `typedUpdate` (observers receive the subject's type, not `object`); Strategy `strategyReturnType`, `strategyParameters` (`["decimal amount"]`); Builder `generateWithMethods` (a `WithX` method per product property; each `Build` returns a new product); Composite exposes `Children`. FactoryMethod's product interface takes its members from the product entity in the model.

### 8.3 Generation: template language

A code template is a tree of five element kinds. Do not confuse code templates with design patterns.

| Element | Behavior |
|---|---|
| Text block | copied unchanged |
| Placeholder | replaced by a value from `Ctx` |
| Nested template | recursively generated |
| `if` block | included when its predicate holds on `Ctx` |
| `loop` block | body repeated per element of a collection in `Ctx` |

Concrete syntax **(proposal)**, Handlebars-like: `{{path}}`, `{{#if path}}…{{/if}}`, `{{#unless path}}…{{/unless}}`, `{{#each path}}…{{this}}…{{/each}}`, `{{> nested}}`. Inside a loop, `{{this.x}}` reads the element and `@index`, `@first`, `@last` describe its position (`{{#unless @last}}, {{/unless}}` for separators). Formatting helpers: `{{camel x}}`, `{{pascal x}}`, `{{lower x}}`, `{{upper x}}`, `{{literal x}}` (a C# literal). Helpers only format values; they carry no pattern logic.

Context `Ctx` for a pattern: `target`, `namespace`, `usings`, `roles`, `options`, `constraints`, plus the model's entity definitions: `entity` (the target), `roleEntities.<role>` (the entity a role names) and `entities.<Name>`.

Evaluation:

```
G(x, Ctx) =
  x                                    if x is text
  Ctx[name]                            if x is a placeholder
  G(S_x, Ctx)                          if x is a nested template
  G(body, Ctx)                         if x is `if` and cond(Ctx) = true
  ∅                                    if x is `if` and cond(Ctx) = false
  ⊕_{v ∈ Ctx[col]} G(body, Ctx[v])     if x is `loop`
```

Rules:

- Each **top-level** `G(pᵢ, Ctx)` call produces exactly one output file. A `foreach` template entry is one top-level call per element. Nested, `if` and `loop` calls produce fragments inside the current file.
- `Files = { G(pᵢ, Ctx) | pᵢ ∈ Templates }`.
- Logic (conditions, loops) lives in templates, not in the engine.
- Implement as a hand-written parser to an AST plus an evaluator using an exhaustive `switch` over node types **(proposal)**. An existing engine (Scriban, Fluid) needs approval first.

Example template `templates/Observer/Subject.cs.tpl`:

```
using System;
{{#each usings}}using {{this}};
{{/each}}
public partial class {{roles.subject}}
{
    private readonly {{options.collectionType}}<{{roles.observer}}> _observers = new();
{{#if constraints.mustHaveSubscribe}}
    public void Subscribe({{roles.observer}} o) => _observers.Add(o);
{{/if}}
{{#if constraints.mustHaveUnsubscribe}}
    public void Unsubscribe({{roles.observer}} o) => _observers.Remove(o);
{{/if}}
    public void {{options.notifyMethod}}()
    {
        foreach (var o in _observers) o.Update(this);
    }
}
```

### 8.4 Verification

Before verification, generated files are reconciled with the project (`OutputReconciler`):

- Project files carrying the PatternGen header that are being regenerated are dropped from the context (they are about to be overwritten).
- Identical files from two patterns are merged; different contents for one path → `PG0015`.
- A generated type the project already declares (unless both declarations are partial) → `PG0016`, instead of a Roslyn `CS0101`.
- Scaffolds whose file name or types already exist in hand-written code are omitted (`PG0017`, info).

Then:

1. Build a `CSharpCompilation` from the project context (`sourceFiles` → syntax trees, `references` → `MetadataReference`), with the project's output kind, nullable context, language version, preprocessor symbols and global usings (explicit ones, plus the SDK's implicit usings when `implicitUsings` is true).
2. References: the **target framework's reference assemblies** found on the backend machine (`dotnet/packs/*.Ref`, the NuGet cache, or `Reference Assemblies\Microsoft\Framework` for .NET Framework), plus `frameworkReferences` (e.g. ASP.NET Core) and `references`. They are cached per framework. If none are found, the backend's runtime is used and `PG0018` (info) says so.
3. Add the syntax trees of the generated files (with the `<auto-generated>` header, so nullable warnings and analyzers skip them).
4. Call `GetDiagnostics()`. Tag each diagnostic with its file and origin.
5. Any `Error` → the pipeline fails and returns diagnostics without files. Warnings are returned with files.

This must catch, for example, a reference to an unresolved type such as `MyService`, or an API that does not exist in the project's target framework.

The API warms the verifier up in the background at startup (`VerifierWarmup`), so the first request is not slower than the rest.

### 8.5 Diagnostic codes

| Code | Meaning |
|---|---|
| PG0001 | Model JSON missing or invalid |
| PG0002 | Unknown pattern / no parser |
| PG0003–PG0006 | Entity type, modifier, name, duplicate |
| PG0007–PG0009 | Pattern key not allowed / wrong type / missing |
| PG0010 | Role must reference an entity |
| PG0011 | Specification predicate failed |
| PG0012 | Target missing |
| PG0013 | Name is not a valid C# identifier or type name |
| PG0014 | Option value not supported |
| PG0015 | Same output path generated with different content |
| PG0016 | Generated type already exists |
| PG0017 | Scaffold skipped (info) |
| PG0018 | Verified with approximate references (info) |
| PG0019 | Entity cannot be emitted as valid C# |
| PG0020 | Constraint check failed |

---

## 9. Definition of done (global)

- `dotnet build` and `dotnet test` pass with no warnings introduced.
- `POST /api/generate` with `samples/order-observer.request.json` returns `success: true` and compilable files matching `Golden/`.
- A model with an unknown pattern, a bad role type or a failing constraint returns `422` with a `PG0xxx` diagnostic and no files.
- Adding a new pattern requires only a `templates/<Pattern>/` folder plus a parser and validator class. The engine is untouched.

---

## 10. Phased task list

Work top to bottom. Complete each phase's acceptance check before moving on.

### Phase 0: Scaffold

- [ ] Create the solution and projects from §4 (`dotnet new sln/classlib/web/xunit`), wire references, add the NuGet packages from §3.
- [ ] Contracts: `netstandard2.0`. Core: `net8.0`. Add `.editorconfig` and `Directory.Build.props` (nullable, `LangVersion 12`, warnings visible).

Acceptance: `dotnet build` is green on an empty skeleton.

### Phase 1: Contracts

- [ ] DTOs from §5 (`GenerateRequest`, `GenerateResponse`, `ProjectContext`, `SourceFileDto`, `GeneratedFile`, `DiagnosticDto`, severity enum).

Acceptance: JSON round-trip test for each DTO.

### Phase 2: Modeling (Module 1)

- [ ] Model classes and JSON deserialization (§7).
- [ ] Entity validation (type ∈ {class, interface, abstract}, modifier sets, name rules).
- [ ] Predicate registry plus predicates from §8.1.
- [ ] `Map` + validator for **Observer** only.

Acceptance: unit tests per predicate; sample model parses; bad role/option/constraint types fail with `PG0xxx`.

### Phase 3: Template engine (Module 3)

- [ ] AST nodes, template parser, evaluator `G(x, Ctx)` per §8.3.
- [ ] Context builder from model + pattern.

Acceptance: unit tests for each element kind (text, placeholder, if true/false, loop, nested, nested-in-loop); one top-level call → one file.

### Phase 4: Catalog (Module 2)

- [ ] `FileSystemTemplateCatalog`, `pattern.json` loader.
- [ ] Observer templates under `templates/Observer/`.

Acceptance: `GetPatternTypes()` returns `Observer`; unknown pattern → `PG` error; golden-file test for the Observer sample.

### Phase 5: Verification (Module 4)

- [ ] `RoslynStaticVerifier` per §8.4.

Acceptance: valid generated code → no errors; code referencing an unresolved `MyService` → `CS0246`; diagnostics carry file, line, column.

### Phase 6: Pipeline and API

- [ ] `GenerationPipeline` wiring all four stages; early exit on first failing stage.
- [ ] Endpoints from §5, Swagger in Development.
- [ ] `samples/order-observer.request.json`.

Acceptance: `WebApplicationFactory` tests for `/api/generate` (200 and 422), `/api/validate`, `/api/patterns`, `/health`.

### Phase 7: VSIX

- [ ] Project, manifest, package (§6).
- [ ] Command, tool windows, `ProjectContextCollector`, `BackendClient`, `ProjectFileWriter`.

Acceptance (Windows only): extension builds; in the Experimental Instance, the command sends a request and shows preview or diagnostics. Report anything you could not verify.

### Phase 8: More patterns

- [ ] FactoryMethod, Strategy, Builder, Composite: add templates, parser and validator per pattern, plus golden tests.

Acceptance: the engine and pipeline have no diff.

---

## 11. Testing strategy

- **Unit:** each predicate; `Map` and validation per pattern; every template element kind; `G` on nested, loop and if combinations.
- **Golden files:** model JSON → expected `.cs` output, compared as text.
- **Verification:** valid code → no errors; unresolved types and broken templates → expected Roslyn diagnostics.
- **API:** `WebApplicationFactory<Program>` integration tests.
- **Sample app:** `examples/PatternGen.SampleApp` is a console app built from every sample's output plus hand-written code. Tests check that all samples regenerate its `Generated/` folder exactly, verified against its real sources, and run its demos (`PatternGen.SampleApp.Tests`). Regenerate with `examples/PatternGen.SampleApp/regenerate.ps1`.
- **Measurements:** `dotnet run -c Release --project tools/PatternGen.Bench -- --out tools/PatternGen.Bench/results.md` compares PatternGen against baselines: (A) model tokens vs. the C# they replace, counted symmetrically in content tokens (no punctuation on either side, no usings/namespace lines), and the generated share of the sample app; (B/C) 29 seeded mistakes and 4 correct models run through a plain template engine (every check off, `PipelineOptions`), an approximation of the previous pipeline (`RoslynStaticVerifier.Legacy()`), each added stage, and the full pipeline; plus pipeline time.
- **VSIX:** manual smoke test only; keep logic in Core so it stays testable.

---

## 12. Known limitations

- Static verification does not guarantee runtime correctness.
- Generated code should be changed through the model or templates, since regeneration overwrites manual edits. Scaffolds and hand-written partial classes are the place for custom code.
- Verification needs the target framework's reference assemblies on the backend machine; otherwise it is approximate (`PG0018`).
- Entities whose name includes a namespace cannot be generated by the Entity pattern; set `namespace` instead.
