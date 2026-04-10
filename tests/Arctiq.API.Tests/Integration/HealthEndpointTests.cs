using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Arctiq.API.Tests.Integration;

public class HealthEndpointTests : IntegrationTestBase
{
    public HealthEndpointTests(ApiFixture factory) : base(factory) { }

    [Fact]
    public async Task GetHealthReady_ReturnsOk()
    {
        var res = await Client.GetAsync("/api/health/ready");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task GetHealthReady_ReturnsExpectedShape()
    {
        var body = await GetAsync<HealthResponse>("/api/health/ready");

        Assert.NotNull(body);
        Assert.Equal("ok", body.Status);
        Assert.NotNull(body.Version);
        Assert.NotEqual(default, body.Timestamp);
    }

    private record HealthResponse(string Status, string Version, DateTime Timestamp);
}
