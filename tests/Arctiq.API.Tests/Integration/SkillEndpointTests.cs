using System.Net;

namespace Arctiq.API.Tests.Integration;

public class SkillEndpointTests : IntegrationTestBase
{
    public SkillEndpointTests(ApiFixture factory) : base(factory) { }

    // ── List ────────────────────────────────────────────────

    [Fact]
    public async Task ListSkills_ReturnsOk()
    {
        var res = await Client.GetAsync("/api/skills");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task ListSkills_ReturnsSeededSkill()
    {
        var (skill, _) = await SeedSkillAsync($"list-skill-{Guid.NewGuid():N}");

        var list = await GetAsync<List<SkillResponse>>("/api/skills");

        Assert.NotNull(list);
        Assert.Contains(list, s => s.Id == skill.Id);
    }

    [Fact]
    public async Task ListSkills_IncludesEvalCaseCount()
    {
        var (skill, _) = await SeedSkillAsync($"count-skill-{Guid.NewGuid():N}");

        var list = await GetAsync<List<SkillResponse>>("/api/skills");
        var dto = list!.First(s => s.Id == skill.Id);

        Assert.Equal(1, dto.EvalCaseCount);
    }

    [Fact]
    public async Task ListSkills_ExcludesDeletedSkills()
    {
        var (skill, _) = await SeedSkillAsync($"deleted-skill-{Guid.NewGuid():N}");
        await RunInScopeAsync(async db =>
        {
            var entity = await db.Skills.FindAsync(skill.Id);
            entity!.IsDeleted = true;
            await db.SaveChangesAsync();
        });

        var list = await GetAsync<List<SkillResponse>>("/api/skills");

        Assert.DoesNotContain(list!, s => s.Id == skill.Id);
    }

    // ── Get ─────────────────────────────────────────────────

    [Fact]
    public async Task GetSkill_ReturnsDetailedSkill()
    {
        var (skill, _) = await SeedSkillAsync($"detail-skill-{Guid.NewGuid():N}");

        var body = await GetAsync<SkillDetailResponse>($"/api/skills/{skill.Id}");

        Assert.NotNull(body);
        Assert.Equal(skill.Id, body.Id);
        Assert.Equal(skill.Name, body.Name);
    }

    [Fact]
    public async Task GetSkill_IncludesVersions()
    {
        var (skill, _) = await SeedSkillAsync($"version-skill-{Guid.NewGuid():N}");

        var body = await GetAsync<SkillDetailResponse>($"/api/skills/{skill.Id}");

        Assert.NotNull(body);
        Assert.NotEmpty(body.Versions);
        Assert.Equal(1, body.Versions[0].VersionNumber);
    }

    [Fact]
    public async Task GetSkill_IncludesEvalSuite()
    {
        var (skill, _) = await SeedSkillAsync($"suite-skill-{Guid.NewGuid():N}");

        var body = await GetAsync<SkillDetailResponse>($"/api/skills/{skill.Id}");

        Assert.NotNull(body?.EvalSuite);
        Assert.NotEmpty(body.EvalSuite.Cases);
    }

    [Fact]
    public async Task GetSkill_IncludesAssertions()
    {
        var (skill, _) = await SeedSkillAsync($"assert-skill-{Guid.NewGuid():N}");

        var body = await GetAsync<SkillDetailResponse>($"/api/skills/{skill.Id}");

        var evalCase = body!.EvalSuite!.Cases[0];
        Assert.NotEmpty(evalCase.Assertions);
        Assert.Equal("Response is friendly", evalCase.Assertions[0].Text);
    }

    [Fact]
    public async Task GetSkill_NotFound_Returns404()
    {
        var res = await Client.GetAsync($"/api/skills/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    // ── Response types ──────────────────────────────────────

    private record SkillResponse(
        Guid Id,
        string Name,
        string Slug,
        string? Description,
        string? RepositoryName,
        int EvalCaseCount,
        int AssertionCount,
        DateTime CreatedAt,
        DateTime UpdatedAt);

    private record SkillDetailResponse(
        Guid Id,
        string Name,
        string Slug,
        string? Description,
        List<SkillVersionResponse> Versions,
        EvalSuiteResponse? EvalSuite);

    private record SkillVersionResponse(
        Guid Id,
        int VersionNumber,
        string? SkillMdBody,
        DateTime CreatedAt);

    private record EvalSuiteResponse(
        Guid Id,
        List<EvalCaseResponse> Cases);

    private record EvalCaseResponse(
        Guid Id,
        string? Name,
        string Prompt,
        List<AssertionResponse> Assertions);

    private record AssertionResponse(
        Guid Id,
        string Text,
        double Weight);
}
