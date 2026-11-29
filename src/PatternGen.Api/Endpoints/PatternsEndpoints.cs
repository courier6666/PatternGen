using PatternGen.Core.Catalog;

namespace PatternGen.Api.Endpoints;

public static class PatternsEndpoints
{
    public static IEndpointRouteBuilder MapPatterns(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/patterns", (ITemplateCatalog catalog) =>
                Results.Ok(catalog.GetPatternTypes()))
            .WithName("ListPatterns")
            .WithTags("Catalog");
        return app;
    }
}
