using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using PatternGen.Contracts;

namespace PatternGen.Api.Tests;

public class ValidateEndpointTests : IClassFixture<PatternGenApiFactory>
{
    private readonly PatternGenApiFactory _factory;

    public ValidateEndpointTests(PatternGenApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Valid_model_returns_200_with_no_errors()
    {
        var sample = JsonDocument.Parse(PatternGenApiFactory.LoadSample("order-observer.request.json"));
        var model = sample.RootElement.GetProperty("model");
        var request = new { model };

        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validate", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidateResponse>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
    }

    [Fact]
    public async Task Unknown_pattern_returns_422_with_PG0002()
    {
        var payload = new
        {
            model = new
            {
                entities = new object[] { },
                patterns = new object[]
                {
                    new { pattern = "NotARealPattern", target = "x", roles = new { } }
                }
            }
        };

        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validate", payload);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidateResponse>();
        Assert.NotNull(body);
        Assert.False(body!.Success);
        Assert.Contains(body.Diagnostics, d => d.Id == "PG0002");
    }

    [Fact]
    public async Task Missing_model_returns_422_with_PG0001()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsync(
            "/api/validate",
            new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ValidateResponse>();
        Assert.NotNull(body);
        Assert.Contains(body!.Diagnostics, d => d.Id == "PG0001");
    }
}
