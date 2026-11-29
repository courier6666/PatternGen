# CLAUDE.md

Project: **PatternGen**, a model-driven, template-based C# code generator.
Frontend: Visual Studio 2022 extension (C# VSIX). Backend: ASP.NET Minimal API (.NET 8).

Full spec, data model, algorithms and phased task list: @README.md. Read it before starting any task.

## Architecture (do not change without asking)

- Two blocks: `PatternGen.Vsix` (frontend) and Core, hosted by `PatternGen.Api` (backend).
- Core is a pipeline of 4 stages behind interfaces: Modeling → Catalog → Generation → Verification.
- Core must not reference Visual Studio, VSIX or ASP.NET assemblies. Only the Api project references ASP.NET.
- `PatternGen.Contracts` targets `netstandard2.0` (the VSIX references it). Keep it DTO-only, with no logic.
- The frontend collects the project context; the backend never reads the user's disk.

## Commands

```
dotnet build PatternGen.sln          # Contracts, Core, Api, tests (VSIX excluded on non-Windows)
dotnet test                          # run after every change to Core or Api
dotnet run --project src/PatternGen.Api
msbuild src/PatternGen.Vsix /restore # Windows only, from a Developer Command Prompt
./examples/PatternGen.SampleApp/regenerate.ps1   # after template/sample changes (API must be running)
dotnet run -c Release --project tools/PatternGen.Bench
```

## Conventions

- C# 12, nullable enabled, file-scoped namespaces, `async` all the way down (pass `CancellationToken`).
- One public type per file. Interfaces named `I*`; pipeline stages implement `IPipelineStage`-style interfaces from `Pipeline/`.
- Pattern support is data-driven: adding a pattern means adding `templates/<Pattern>/` plus a parser and validator class (discovered by reflection, no registration). Never edit the engine for a new pattern.
- Templates must render byte-identical output for the Golden samples; new features go behind options or `{{#if}}` blocks that are off by default.
- Roles, options and constraints are `Dictionary<string, object?>` at the JSON boundary, then parsed into pattern-specific models.
- Error codes: `PG0xxx` for model/validation errors, Roslyn `CSxxxx` for verification.
- Tests: xUnit. Add or update tests in the same change as the code. Golden-file tests live in `tests/**/Golden/`.

## Rules

- Do NOT create the VSIX project with `dotnet new`. It has no template. Hand-write the csproj, `source.extension.vsixmanifest` and package class as described in README §6.
- Do NOT hard-code pattern logic (Observer etc.) in the template engine.
- Do NOT write generated files to disk from the backend. Return them in the response; the VSIX writes them.
- Do NOT modify files under `samples/` or `**/Golden/` to make a test pass; fix the code.
- All Visual Studio API calls must be async and switch to the UI thread explicitly where required.
- Bind the API to `127.0.0.1` by default. Requests contain user source code.
- Ask before adding a NuGet dependency that is not listed in README §3.

## Working style

- Work one phase at a time from README §10. Finish a phase (build + tests green) before starting the next.
- After each phase, state what was done and what the acceptance check showed.
- If the spec is ambiguous or marked *(proposal)*, pick the proposed default, note it in the summary, and continue.
