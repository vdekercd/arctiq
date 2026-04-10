using Arctiq.API.Data;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Skills;

public class GetSkillEndpoint : EndpointWithoutRequest<SkillDetailDto>
{
    private readonly ArctiqDbContext _db;

    public GetSkillEndpoint(ArctiqDbContext db)
    {
        _db = db;
    }

    public override void Configure()
    {
        Get("/api/skills/{id}");
        AllowAnonymous();
        Options(x => x.WithTags("Skills"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id = Route<Guid>("id");

        var skill = await _db.Skills
            .Where(s => s.Id == id && !s.IsDeleted)
            .Include(s => s.Repository)
            .Include(s => s.Versions.OrderByDescending(v => v.VersionNumber))
            .Include(s => s.EvalSuite).ThenInclude(es => es!.Cases.OrderBy(c => c.DisplayOrder))
                .ThenInclude(c => c.Assertions.OrderBy(a => a.DisplayOrder))
            .FirstOrDefaultAsync(ct);

        if (skill is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }

        var latestVersion = skill.Versions.FirstOrDefault();

        await SendAsync(new SkillDetailDto
        {
            Id = skill.Id,
            Name = skill.Name,
            Slug = skill.Slug,
            Description = skill.Description,
            RepositoryId = skill.RepositoryId,
            RepositoryName = skill.Repository.DisplayName,
            LatestVersion = latestVersion is not null ? new SkillVersionDto
            {
                Id = latestVersion.Id,
                VersionNumber = latestVersion.VersionNumber,
                Frontmatter = latestVersion.Frontmatter,
                MarkdownBody = latestVersion.SkillMdBody,
                SourceType = latestVersion.SourceType,
                SourceRef = latestVersion.SourceRef,
                CreatedAt = latestVersion.CreatedAt,
            } : null,
            Versions = skill.Versions.Select(v => new SkillVersionDto
            {
                Id = v.Id,
                VersionNumber = v.VersionNumber,
                Frontmatter = v.Frontmatter,
                MarkdownBody = v.SkillMdBody,
                SourceType = v.SourceType,
                SourceRef = v.SourceRef,
                CreatedAt = v.CreatedAt,
            }).ToList(),
            VersionCount = skill.Versions.Count,
            EvalSuite = skill.EvalSuite is not null ? new EvalSuiteDto
            {
                Id = skill.EvalSuite.Id,
                Cases = skill.EvalSuite.Cases.Select(c => new EvalCaseDto
                {
                    Id = c.Id,
                    ExternalId = c.ExternalId,
                    Name = c.Name,
                    Prompt = c.Prompt,
                    ExpectedOutput = c.ExpectedOutput,
                    Assertions = c.Assertions.Select(a => new AssertionDto
                    {
                        Id = a.Id,
                        ExternalId = a.ExternalId,
                        Text = a.Text,
                        Weight = a.Weight,
                    }).ToList(),
                }).ToList(),
            } : null,
            CreatedAt = skill.CreatedAt,
            UpdatedAt = skill.UpdatedAt,
        }, cancellation: ct);
    }
}

public record SkillDetailDto
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Slug { get; init; }
    public string? Description { get; init; }
    public Guid RepositoryId { get; init; }
    public string? RepositoryName { get; init; }
    public SkillVersionDto? LatestVersion { get; init; }
    public List<SkillVersionDto> Versions { get; init; } = [];
    public int VersionCount { get; init; }
    public EvalSuiteDto? EvalSuite { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}

public record SkillVersionDto
{
    public Guid Id { get; init; }
    public int VersionNumber { get; init; }
    public required string Frontmatter { get; init; }
    public required string MarkdownBody { get; init; }
    public string? SourceType { get; init; }
    public string? SourceRef { get; init; }
    public DateTime CreatedAt { get; init; }
}

public record EvalSuiteDto
{
    public Guid Id { get; init; }
    public List<EvalCaseDto> Cases { get; init; } = [];
}

public record EvalCaseDto
{
    public Guid Id { get; init; }
    public int ExternalId { get; init; }
    public string? Name { get; init; }
    public required string Prompt { get; init; }
    public string? ExpectedOutput { get; init; }
    public List<AssertionDto> Assertions { get; init; } = [];
}

public record AssertionDto
{
    public Guid Id { get; init; }
    public required string ExternalId { get; init; }
    public required string Text { get; init; }
    public double Weight { get; init; }
}
