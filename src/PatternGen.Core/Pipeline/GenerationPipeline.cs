using System.Text.Json;
using PatternGen.Contracts;
using PatternGen.Core.Catalog;
using PatternGen.Core.Generation.Context;
using PatternGen.Core.Generation.Evaluator;
using PatternGen.Core.Generation.Output;
using PatternGen.Core.Modeling.Model;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;
using PatternGen.Core.Projects;
using PatternGen.Core.Verification;

namespace PatternGen.Core.Pipeline;

public sealed class GenerationPipeline
{
    private readonly ITemplateCatalog _catalog;
    private readonly ModelJsonParser _modelParser;
    private readonly EntityValidator _entityValidator;
    private readonly IReadOnlyDictionary<string, IPatternModelParser> _patternParsers;
    private readonly IReadOnlyDictionary<string, IPatternValidator> _patternValidators;
    private readonly SpecificationRunner _specificationRunner;
    private readonly TemplateContextFactory _contextFactory;
    private readonly IStaticVerifier _verifier;
    private readonly PatternFileGenerator _fileGenerator;
    private readonly OutputReconciler _reconciler = new();
    private readonly PipelineOptions _options;

    public GenerationPipeline(
        ITemplateCatalog catalog,
        ModelJsonParser modelParser,
        EntityValidator entityValidator,
        IEnumerable<IPatternModelParser> patternParsers,
        IEnumerable<IPatternValidator> patternValidators,
        SpecificationRunner specificationRunner,
        TemplateContextFactory contextFactory,
        IStaticVerifier verifier,
        TemplateEvaluator? evaluator = null,
        PipelineOptions? options = null)
    {
        _options = options ?? PipelineOptions.Full;
        _catalog = catalog;
        _modelParser = modelParser;
        _entityValidator = entityValidator;
        _patternParsers = patternParsers.ToDictionary(p => p.PatternType, StringComparer.Ordinal);
        _patternValidators = patternValidators.ToDictionary(v => v.PatternType, StringComparer.Ordinal);
        _specificationRunner = specificationRunner;
        _contextFactory = contextFactory;
        _verifier = verifier;
        _fileGenerator = new PatternFileGenerator(evaluator);
    }

    public async Task<PipelineResult> GenerateAsync(
        object? modelJson,
        ProjectContext projectContext,
        CancellationToken cancellationToken = default)
    {
        var projectIndex = ProjectTypeIndex.Build(projectContext.SourceFiles.Select(s => (s.Path, s.Content)));

        var modeling = RunModelingStages(modelJson, projectIndex);
        if (modeling.Errors is { } earlyErrors)
            return Fail(earlyErrors);

        var generated = GenerateFiles(modeling.Model!, modeling.Patterns!, projectContext, projectIndex);

        var reconciled = _options.Reconcile
            ? _reconciler.Reconcile(generated, projectContext.SourceFiles)
            : new ReconcileResult(generated, projectContext.SourceFiles, new ValidationResult());
        var diagnostics = new ValidationResult();
        diagnostics.Merge(modeling.Diagnostics!);
        diagnostics.Merge(reconciled.Diagnostics);
        if (diagnostics.HasErrors)
            return Fail(diagnostics);

        var files = reconciled.Files
            .Select(f => f.Scaffold ? f : f with { Content = GeneratedFileHeader.Apply(f.Content) })
            .ToList();

        if (!_options.Verify)
            return new PipelineResult(true, files, Combine(diagnostics, Array.Empty<DiagnosticDto>()));

        var verification = await _verifier.VerifyAsync(
            projectContext with { SourceFiles = reconciled.ProjectSources },
            files,
            cancellationToken).ConfigureAwait(false);

        var combined = Combine(diagnostics, verification.Diagnostics);
        return verification.HasErrors
            ? new PipelineResult(false, Array.Empty<GeneratedFile>(), combined)
            : new PipelineResult(true, files, combined);
    }

    public ValidationResult Validate(object? modelJson, ProjectContext? projectContext = null)
    {
        var index = projectContext is null
            ? null
            : ProjectTypeIndex.Build(projectContext.SourceFiles.Select(s => (s.Path, s.Content)));
        var modeling = RunModelingStages(modelJson, index);
        return modeling.Errors ?? modeling.Diagnostics!;
    }

    private ModelingStages RunModelingStages(object? modelJson, ProjectTypeIndex? projectIndex)
    {
        var parseResult = ParseModel(modelJson);
        if (!parseResult.Success)
            return ModelingStages.FromErrors(parseResult.Diagnostics);

        var model = parseResult.Model!;
        var diagnostics = new ValidationResult();
        diagnostics.Merge(_entityValidator.Validate(model));
        if (diagnostics.HasErrors)
            return ModelingStages.FromErrors(diagnostics);

        var modelContext = new ModelContext(model);
        var patterns = new List<ResolvedPattern>();

        foreach (var spec in model.Patterns)
        {
            if (!_catalog.TryGet(spec.Pattern, out var manifest))
            {
                diagnostics.Add(PgDiagnostic.Error(
                    PgErrorCode.UnknownPattern,
                    $"Unknown pattern '{spec.Pattern}'. Known patterns: {string.Join(", ", _catalog.GetPatternTypes())}."));
                continue;
            }

            if (!_patternParsers.TryGetValue(spec.Pattern, out var parser))
            {
                diagnostics.Add(PgDiagnostic.Error(
                    PgErrorCode.UnknownPattern,
                    $"Pattern '{spec.Pattern}' is in the catalog but no parser is registered."));
                continue;
            }

            var patternParse = parser.Parse(spec);
            if (!patternParse.Success)
            {
                diagnostics.Merge(patternParse.Diagnostics);
                continue;
            }

            var patternModel = patternParse.Model!;

            if (_options.PatternValidators && _patternValidators.TryGetValue(spec.Pattern, out var validator))
            {
                var customValidation = validator.Validate(patternModel, modelContext);
                diagnostics.Merge(customValidation);
                if (customValidation.HasErrors) continue;
            }

            var predicateCtx = new PredicateContext(modelContext, patternModel.Roles, projectIndex);
            var specValidation = _options.Specification
                ? _specificationRunner.Run(manifest.Specification, predicateCtx, spec.Pattern)
                : new ValidationResult();
            if (_options.ConstraintChecks)
                specValidation.Merge(_specificationRunner.RunConstraintChecks(
                    manifest.ConstraintChecks, patternModel.Constraints, predicateCtx, spec.Pattern));
            diagnostics.Merge(specValidation);
            if (specValidation.HasErrors) continue;

            patterns.Add(new ResolvedPattern(spec, patternModel, manifest));
        }

        if (diagnostics.HasErrors)
            return ModelingStages.FromErrors(diagnostics);

        return ModelingStages.Success(model, patterns, diagnostics);
    }

    private List<GeneratedFile> GenerateFiles(
        ModelRoot model,
        IReadOnlyList<ResolvedPattern> patterns,
        ProjectContext projectContext,
        ProjectTypeIndex projectIndex)
    {
        var files = new List<GeneratedFile>();
        foreach (var pattern in patterns)
        {
            var ns = ResolveNamespace(pattern, model, projectContext, projectIndex);
            var context = _contextFactory.Build(pattern.Model, model, ns);
            files.AddRange(_fileGenerator.Generate(pattern.Manifest, context));
        }
        return files;
    }

    /// <summary>
    /// The pattern's "namespace", else the model's, else the namespace in which the project already declares the
    /// target (so partial classes join the existing type), else the project's root namespace.
    /// </summary>
    private static string ResolveNamespace(ResolvedPattern pattern, ModelRoot model, ProjectContext project, ProjectTypeIndex index)
    {
        if (pattern.Spec.Namespace is not null) return pattern.Spec.Namespace;
        if (model.Namespace is not null) return model.Namespace;

        var existing = index.Find(pattern.Model.Target).Select(t => t.Namespace).Distinct(StringComparer.Ordinal).ToList();
        if (existing.Count == 1) return existing[0];

        return project.RootNamespace;
    }

    private ModelParseResult ParseModel(object? modelJson) => modelJson switch
    {
        null => ModelParseResult.Fail(PgDiagnostic.Error(PgErrorCode.ModelParse, "Model is missing.")),
        JsonElement e when e.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null =>
            ModelParseResult.Fail(PgDiagnostic.Error(PgErrorCode.ModelParse, "Model is missing.")),
        JsonElement e => _modelParser.Parse(e),
        string s => _modelParser.Parse(s),
        _ => _modelParser.Parse(JsonSerializer.Serialize(modelJson))
    };

    private static IReadOnlyList<DiagnosticDto> Combine(ValidationResult pg, IReadOnlyList<DiagnosticDto> roslyn)
    {
        var list = new List<DiagnosticDto>(pg.Diagnostics.Count + roslyn.Count);
        foreach (var d in pg.Diagnostics) list.Add(d.ToDto());
        foreach (var d in roslyn) list.Add(d);
        return list;
    }

    private static PipelineResult Fail(ValidationResult diagnostics)
        => new(false, Array.Empty<GeneratedFile>(), diagnostics.Diagnostics.Select(d => d.ToDto()).ToArray());

    private sealed record ResolvedPattern(PatternSpec Spec, PatternModel Model, PatternManifest Manifest);

    private readonly struct ModelingStages
    {
        public ModelRoot? Model { get; }
        public IReadOnlyList<ResolvedPattern>? Patterns { get; }
        public ValidationResult? Diagnostics { get; }
        public ValidationResult? Errors { get; }

        private ModelingStages(
            ModelRoot? model,
            IReadOnlyList<ResolvedPattern>? patterns,
            ValidationResult? diagnostics,
            ValidationResult? errors)
        {
            Model = model;
            Patterns = patterns;
            Diagnostics = diagnostics;
            Errors = errors;
        }

        public static ModelingStages Success(ModelRoot model, IReadOnlyList<ResolvedPattern> patterns, ValidationResult diagnostics)
            => new(model, patterns, diagnostics, null);

        public static ModelingStages FromErrors(ValidationResult errors)
            => new(null, null, null, errors);
    }
}
