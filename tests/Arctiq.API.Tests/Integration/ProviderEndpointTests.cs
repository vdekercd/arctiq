using System.Net;
using System.Text.Json;

namespace Arctiq.API.Tests.Integration;

public class ProviderEndpointTests : IntegrationTestBase
{
    public ProviderEndpointTests(ApiFixture factory) : base(factory) { }

    // ── List ────────────────────────────────────────────────

    [Fact]
    public async Task ListProviders_ReturnsOk()
    {
        var res = await Client.GetAsync("/api/providers");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task ListProviders_ReturnsSeededProvider()
    {
        var provider = await SeedProviderAsync(name: $"List-{Guid.NewGuid():N}");

        var list = await GetAsync<List<ProviderResponse>>("/api/providers");

        Assert.NotNull(list);
        Assert.Contains(list, p => p.Id == provider.Id);
    }

    [Fact]
    public async Task ListProviders_MasksApiKeys()
    {
        await SeedProviderAsync(name: $"Masked-{Guid.NewGuid():N}");

        var list = await GetAsync<List<ProviderResponse>>("/api/providers");

        foreach (var p in list!.Where(p => p.MaskedApiKey is not null))
            Assert.Contains("••••", p.MaskedApiKey!);
    }

    // ── Create ──────────────────────────────────────────────

    [Fact]
    public async Task CreateProvider_ReturnsCreated()
    {
        var (status, body) = await PostAsync<ProviderResponse>("/api/providers", new
        {
            providerType = "ollama",
            displayName = $"Create-{Guid.NewGuid():N}",
        });

        Assert.Equal(HttpStatusCode.Created, status);
        Assert.NotNull(body);
        Assert.Equal("ollama", body.ProviderType);
    }

    [Fact]
    public async Task CreateProvider_WithApiKey_MasksInResponse()
    {
        var (_, body) = await PostAsync<ProviderResponse>("/api/providers", new
        {
            providerType = "openai",
            displayName = $"KeyTest-{Guid.NewGuid():N}",
            apiKey = "sk-abcdefghijklmnop",
        });

        Assert.NotNull(body?.MaskedApiKey);
        Assert.Contains("••••", body!.MaskedApiKey!);
    }

    [Fact]
    public async Task CreateProvider_InvalidType_ReturnsBadRequest()
    {
        var res = await Client.PostAsJsonAsync("/api/providers", new
        {
            providerType = "invalid",
            displayName = "Bad",
        });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task CreateProvider_EmptyName_ReturnsBadRequest()
    {
        var res = await Client.PostAsJsonAsync("/api/providers", new
        {
            providerType = "openai",
            displayName = "",
        });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    // ── Update ──────────────────────────────────────────────

    [Fact]
    public async Task UpdateProvider_ChangesDisplayName()
    {
        var provider = await SeedProviderAsync(name: $"Before-{Guid.NewGuid():N}");
        var newName = $"After-{Guid.NewGuid():N}";

        var (status, body) = await PutAsync<ProviderResponse>(
            $"/api/providers/{provider.Id}",
            new { displayName = newName });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(newName, body!.DisplayName);
    }

    [Fact]
    public async Task UpdateProvider_NotFound_Returns404()
    {
        var (status, _) = await PutAsync<ProviderResponse>(
            $"/api/providers/{Guid.NewGuid()}",
            new { displayName = "nope" });

        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    // ── Delete ──────────────────────────────────────────────

    [Fact]
    public async Task DeleteProvider_ReturnsNoContent()
    {
        var provider = await SeedProviderAsync(name: $"Delete-{Guid.NewGuid():N}");

        var status = await DeleteAsync($"/api/providers/{provider.Id}");

        Assert.Equal(HttpStatusCode.NoContent, status);
    }

    [Fact]
    public async Task DeleteProvider_NotFound_Returns404()
    {
        var status = await DeleteAsync($"/api/providers/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    // ── Response types ──────────────────────────────────────

    private record ProviderResponse(
        Guid Id,
        string ProviderType,
        string DisplayName,
        string? MaskedApiKey,
        string? BaseUrl,
        string Status,
        DateTime CreatedAt,
        DateTime UpdatedAt);
}
