using System.Net;
using System.Net.Http.Json;

namespace PatternGen.Api.Tests;

public class PatternsEndpointTests : IClassFixture<PatternGenApiFactory>
{
    private readonly PatternGenApiFactory _factory;

    public PatternsEndpointTests(PatternGenApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Patterns_lists_observer()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/patterns");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var patterns = await response.Content.ReadFromJsonAsync<string[]>();
        Assert.NotNull(patterns);
        Assert.Contains("Observer", patterns!);
    }
}
