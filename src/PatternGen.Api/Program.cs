using PatternGen.Api;
using PatternGen.Api.Endpoints;
using PatternGen.Core.Catalog;
using PatternGen.Core.Generation.Context;
using PatternGen.Core.Generation.Evaluator;
using PatternGen.Core.Modeling.Parsing;
using PatternGen.Core.Modeling.Validation;
using PatternGen.Core.Pipeline;
using PatternGen.Core.Verification;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSwaggerGen();
}

builder.Services.AddSingleton<ITemplateCatalog>(sp =>
{
    var env = sp.GetRequiredService<IWebHostEnvironment>();
    var config = sp.GetRequiredService<IConfiguration>();
    var configured = config["Templates:Path"] ?? "templates";
    return new FileSystemTemplateCatalog(
        TemplatesPathResolver.Resolve(configured, env.ContentRootPath, AppContext.BaseDirectory));
});

builder.Services.AddSingleton(StandardPredicates.CreateRegistry());
builder.Services.AddSingleton<ModelJsonParser>();
builder.Services.AddSingleton<EntityValidator>();
builder.Services.AddSingleton<SpecificationRunner>();
builder.Services.AddSingleton<TemplateContextFactory>();
builder.Services.AddSingleton<TemplateEvaluator>();
builder.Services.AddSingleton<ReferenceAssemblyResolver>();
builder.Services.AddSingleton<IStaticVerifier>(sp => new RoslynStaticVerifier(sp.GetRequiredService<ReferenceAssemblyResolver>()));
builder.Services.AddHostedService<VerifierWarmup>();

// Pattern parsers and validators are discovered, so a new pattern needs no registration here.
foreach (var parser in PatternComponents.Parsers())
    builder.Services.AddSingleton(parser);
foreach (var validator in PatternComponents.Validators())
    builder.Services.AddSingleton(validator);

builder.Services.AddScoped<GenerationPipeline>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapHealth();
app.MapPatterns();
app.MapSchema();
app.MapGenerate();

app.Run();

public partial class Program;
