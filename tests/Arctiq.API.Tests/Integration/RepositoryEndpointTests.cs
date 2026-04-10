using System.Net;

namespace Arctiq.API.Tests.Integration;

public class RepositoryEndpointTests : IntegrationTestBase
{
    public RepositoryEndpointTests(ApiFixture factory) : base(factory) { }

    // ── List ────────────────────────────────────────────────

    [Fact]
    public async Task ListRepositories_ReturnsOk()
    {
        var res = await Client.GetAsync("/api/repositories");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task ListRepositories_ReturnsSeededRepo()
    {
        var repo = await SeedRepositoryAsync(name: $"ListRepo-{Guid.NewGuid():N}");

        var list = await GetAsync<List<RepositoryResponse>>("/api/repositories");

        Assert.NotNull(list);
        Assert.Contains(list, r => r.Id == repo.Id);
    }

    [Fact]
    public async Task ListRepositories_FilterByProvider()
    {
        await SeedRepositoryAsync(provider: "gitlab", name: $"GitLab-{Guid.NewGuid():N}");

        var list = await GetAsync<List<RepositoryResponse>>("/api/repositories?provider=gitlab");

        Assert.NotNull(list);
        Assert.All(list, r => Assert.Equal("gitlab", r.Provider));
    }

    // ── Create ──────────────────────────────────────────────

    [Fact]
    public async Task CreateRepository_ReturnsCreated()
    {
        var (status, body) = await PostAsync<RepositoryResponse>("/api/repositories", new
        {
            provider = "github",
            displayName = $"NewRepo-{Guid.NewGuid():N}",
            url = $"https://github.com/org/{Guid.NewGuid()}",
        });

        Assert.Equal(HttpStatusCode.Created, status);
        Assert.NotNull(body);
        Assert.Equal("github", body.Provider);
        Assert.Equal("pending", body.Status);
    }

    [Fact]
    public async Task CreateRepository_InvalidProvider_ReturnsBadRequest()
    {
        var res = await Client.PostAsJsonAsync("/api/repositories", new
        {
            provider = "svn",
            displayName = "Bad",
            url = "https://example.com/repo",
        });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task CreateRepository_EmptyUrl_ReturnsBadRequest()
    {
        var res = await Client.PostAsJsonAsync("/api/repositories", new
        {
            provider = "github",
            displayName = "Test",
            url = "",
        });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    // ── Get ─────────────────────────────────────────────────

    [Fact]
    public async Task GetRepository_ReturnsRepo()
    {
        var repo = await SeedRepositoryAsync(name: $"Get-{Guid.NewGuid():N}");

        var body = await GetAsync<RepositoryResponse>($"/api/repositories/{repo.Id}");

        Assert.NotNull(body);
        Assert.Equal(repo.Id, body.Id);
    }

    [Fact]
    public async Task GetRepository_NotFound_Returns404()
    {
        var res = await Client.GetAsync($"/api/repositories/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task GetRepository_NeverExposesToken()
    {
        var repo = await SeedRepositoryAsync(name: $"Secret-{Guid.NewGuid():N}");

        var json = await Client.GetStringAsync($"/api/repositories/{repo.Id}");

        Assert.DoesNotContain("encryptedToken", json, StringComparison.OrdinalIgnoreCase);
    }

    // ── Update ──────────────────────────────────────────────

    [Fact]
    public async Task UpdateRepository_ChangesFields()
    {
        var repo = await SeedRepositoryAsync(name: $"UpdateBefore-{Guid.NewGuid():N}");
        var newName = $"UpdateAfter-{Guid.NewGuid():N}";

        var (status, body) = await PutAsync<RepositoryResponse>(
            $"/api/repositories/{repo.Id}",
            new { displayName = newName, description = "Updated" });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(newName, body!.DisplayName);
        Assert.Equal("Updated", body.Description);
    }

    [Fact]
    public async Task UpdateRepository_NotFound_Returns404()
    {
        var (status, _) = await PutAsync<RepositoryResponse>(
            $"/api/repositories/{Guid.NewGuid()}",
            new { displayName = "nope" });

        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    // ── Delete ──────────────────────────────────────────────

    [Fact]
    public async Task DeleteRepository_ReturnsNoContent()
    {
        var repo = await SeedRepositoryAsync(name: $"Delete-{Guid.NewGuid():N}");

        var status = await DeleteAsync($"/api/repositories/{repo.Id}");

        Assert.Equal(HttpStatusCode.NoContent, status);
    }

    [Fact]
    public async Task DeleteRepository_NotFound_Returns404()
    {
        var status = await DeleteAsync($"/api/repositories/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    // ── Response type ───────────────────────────────────────

    private record RepositoryResponse(
        Guid Id,
        string Provider,
        string DisplayName,
        string Url,
        string? Organization,
        string? DefaultBranch,
        string? SkillsPath,
        string Status,
        string? Description,
        bool IsPrivate,
        int? Stars,
        bool HasToken,
        DateTime CreatedAt,
        DateTime UpdatedAt);
}
