using System.Net;
using Arctiq.API.Data.Entities;

namespace Arctiq.API.Tests.Integration;

public class RunEndpointTests : IntegrationTestBase
{
    public RunEndpointTests(ApiFixture factory) : base(factory) { }

    // ── List ────────────────────────────────────────────────

    [Fact]
    public async Task ListRuns_ReturnsOk()
    {
        var res = await Client.GetAsync("/api/runs");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task ListRuns_ReturnsSeededRun()
    {
        var (run, _, _) = await SeedRunAsync();

        var list = await GetAsync<List<RunResponse>>("/api/runs");

        Assert.NotNull(list);
        Assert.Contains(list, r => r.Id == run.Id);
    }

    [Fact]
    public async Task ListRuns_IncludesSkillAndProviderNames()
    {
        var (run, skill, provider) = await SeedRunAsync();

        var list = await GetAsync<List<RunResponse>>("/api/runs");
        var dto = list!.First(r => r.Id == run.Id);

        Assert.Equal(skill.Name, dto.SkillName);
        Assert.Equal(provider.DisplayName, dto.ProviderName);
        Assert.Equal("gpt-4o", dto.Model);
    }

    // ── Create ──────────────────────────────────────────────

    [Fact]
    public async Task CreateRun_ReturnsCreated()
    {
        var (skill, _) = await SeedSkillAsync();
        var provider = await SeedProviderAsync();

        var (status, body) = await PostAsync<RunResponse>("/api/runs", new
        {
            skillId = skill.Id,
            providerId = provider.Id,
            model = "claude-3.5-sonnet",
        });

        Assert.Equal(HttpStatusCode.Created, status);
        Assert.NotNull(body);
        Assert.Equal(RunStatus.Draft, body.Status);
        Assert.Equal("claude-3.5-sonnet", body.Model);
    }

    [Fact]
    public async Task CreateRun_InvalidSkillId_Returns404()
    {
        var provider = await SeedProviderAsync();

        var (status, _) = await PostAsync<RunResponse>("/api/runs", new
        {
            skillId = Guid.NewGuid(),
            providerId = provider.Id,
            model = "gpt-4o",
        });

        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    [Fact]
    public async Task CreateRun_InvalidProviderId_Returns404()
    {
        var (skill, _) = await SeedSkillAsync();

        var (status, _) = await PostAsync<RunResponse>("/api/runs", new
        {
            skillId = skill.Id,
            providerId = Guid.NewGuid(),
            model = "gpt-4o",
        });

        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    [Fact]
    public async Task CreateRun_EmptyModel_ReturnsBadRequest()
    {
        var res = await Client.PostAsJsonAsync("/api/runs", new
        {
            skillId = Guid.NewGuid(),
            providerId = Guid.NewGuid(),
            model = "",
        });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    // ── Get ─────────────────────────────────────────────────

    [Fact]
    public async Task GetRun_ReturnsDetailedRun()
    {
        var (run, _, _) = await SeedRunAsync();

        var body = await GetAsync<RunDetailResponse>($"/api/runs/{run.Id}");

        Assert.NotNull(body);
        Assert.Equal(run.Id, body.Id);
        Assert.NotNull(body.Cases);
    }

    [Fact]
    public async Task GetRun_NotFound_Returns404()
    {
        var res = await Client.GetAsync($"/api/runs/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task GetRun_IncludesEvalCases()
    {
        var (run, _, _) = await SeedRunAsync();

        var body = await GetAsync<RunDetailResponse>($"/api/runs/{run.Id}");

        Assert.NotNull(body);
        Assert.NotEmpty(body.Cases);
        Assert.Equal("Test Case", body.Cases[0].Name);
    }

    // ── Update ──────────────────────────────────────────────

    [Fact]
    public async Task UpdateRun_ChangesModel()
    {
        var (run, _, _) = await SeedRunAsync();

        var (status, body) = await PutAsync<RunResponse>(
            $"/api/runs/{run.Id}",
            new { model = "gpt-4o-mini" });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("gpt-4o-mini", body!.Model);
    }

    [Fact]
    public async Task UpdateRun_ChangeSkill()
    {
        var (run, _, _) = await SeedRunAsync();
        var (newSkill, _) = await SeedSkillAsync("new-skill");

        var (status, body) = await PutAsync<RunResponse>(
            $"/api/runs/{run.Id}",
            new { skillId = newSkill.Id });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(newSkill.Name, body!.SkillName);
    }

    [Fact]
    public async Task UpdateRun_NotFound_Returns404()
    {
        var (status, _) = await PutAsync<RunResponse>(
            $"/api/runs/{Guid.NewGuid()}",
            new { model = "nope" });

        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    // ── Launch ──────────────────────────────────────────────

    [Fact]
    public async Task LaunchRun_ChangesStatusToRunning()
    {
        var (run, _, _) = await SeedRunAsync();

        var (status, body) = await PostAsync<RunResponse>($"/api/runs/{run.Id}/launch");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(RunStatus.Running, body!.Status);
    }

    [Fact]
    public async Task LaunchRun_NotFound_Returns404()
    {
        var (status, _) = await PostAsync<RunResponse>($"/api/runs/{Guid.NewGuid()}/launch");
        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    // ── Cancel ──────────────────────────────────────────────

    [Fact]
    public async Task CancelRun_ChangesStatusToDraft()
    {
        var (run, _, _) = await SeedRunAsync(status: RunStatus.Running);

        var (status, body) = await PostAsync<RunResponse>($"/api/runs/{run.Id}/cancel");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(RunStatus.Draft, body!.Status);
    }

    [Fact]
    public async Task CancelRun_NotFound_Returns404()
    {
        var (status, _) = await PostAsync<RunResponse>($"/api/runs/{Guid.NewGuid()}/cancel");
        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    // ── Restart ─────────────────────────────────────────────

    [Fact]
    public async Task RestartRun_ChangesStatusToRunning()
    {
        var (run, _, _) = await SeedRunAsync(status: RunStatus.Failed);

        var (status, body) = await PostAsync<RunResponse>($"/api/runs/{run.Id}/restart");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(RunStatus.Running, body!.Status);
    }

    [Fact]
    public async Task RestartRun_NotFound_Returns404()
    {
        var (status, _) = await PostAsync<RunResponse>($"/api/runs/{Guid.NewGuid()}/restart");
        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    // ── Response types ──────────────────────────────────────

    private record RunResponse(
        Guid Id,
        Guid SkillId,
        string SkillName,
        int? SkillVersion,
        Guid ProviderId,
        string ProviderName,
        string Model,
        string Status,
        double? Score,
        double? TotalCostDollars,
        DateTime CreatedAt,
        DateTime UpdatedAt);

    private record RunCaseResponse(
        Guid Id,
        string Name,
        int DisplayOrder,
        string CaseStatus,
        double? Score);

    private record RunDetailResponse(
        Guid Id,
        Guid SkillId,
        string SkillName,
        Guid ProviderId,
        string ProviderName,
        string Model,
        string Status,
        List<RunCaseResponse> Cases,
        string? SkillContent);
}
