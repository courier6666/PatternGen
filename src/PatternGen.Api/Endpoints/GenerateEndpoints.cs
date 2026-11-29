using PatternGen.Contracts;
using PatternGen.Core.Pipeline;

namespace PatternGen.Api.Endpoints;

public static class GenerateEndpoints
{
    public static IEndpointRouteBuilder MapGenerate(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/generate", async (
            GenerateRequest request,
            GenerationPipeline pipeline,
            CancellationToken cancellationToken) =>
        {
            var result = await pipeline.GenerateAsync(
                request.Model,
                request.ProjectContext,
                cancellationToken).ConfigureAwait(false);

            var response = new GenerateResponse
            {
                Success = result.Success,
                Files = result.Files,
                Diagnostics = result.Diagnostics
            };

            return result.Success
                ? Results.Ok(response)
                : Results.UnprocessableEntity(response);
        })
        .WithName("Generate")
        .WithTags("Pipeline");

        app.MapPost("/api/validate", (
            ValidateRequest request,
            GenerationPipeline pipeline) =>
        {
            var validation = pipeline.Validate(request.Model, request.ProjectContext);
            var response = new ValidateResponse
            {
                Success = !validation.HasErrors,
                Diagnostics = validation.Diagnostics.Select(d => d.ToDto()).ToArray()
            };

            return validation.HasErrors
                ? Results.UnprocessableEntity(response)
                : Results.Ok(response);
        })
        .WithName("Validate")
        .WithTags("Pipeline");

        return app;
    }
}
