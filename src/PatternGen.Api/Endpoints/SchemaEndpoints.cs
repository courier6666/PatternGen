using PatternGen.Core.Catalog;

namespace PatternGen.Api.Endpoints;

public static class SchemaEndpoints
{
    public static IEndpointRouteBuilder MapSchema(this IEndpointRouteBuilder app)
    {
        // JSON Schema of the model, built from the template catalog. Point an editor at it with
        // "$schema": "http://127.0.0.1:5020/api/schema" for completion and validation.
        app.MapGet("/api/schema", (ITemplateCatalog catalog) =>
                Results.Text(ModelSchemaBuilder.Build(catalog).ToJsonString(), "application/schema+json"))
            .WithName("ModelSchema")
            .WithTags("Catalog");
        return app;
    }
}
