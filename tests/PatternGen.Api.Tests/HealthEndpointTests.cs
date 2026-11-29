using System.Net;
using System.Net.Http.Json;

namespace PatternGen.Api.Tests;

public class HealthEndpointTests : IClassFixture<PatternGenApiFactory>
{
    private readonly PatternGenApiFactory _factory;

    public HealthEndpointTests(PatternGenApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Health_returns_ok_json()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.NotNull(body);
        Assert.Equal("ok", body!["status"]);
    }
}
