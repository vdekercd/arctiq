using Arctiq.API.Data;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Skills;

public class ListSkillsEndpoint : EndpointWithoutRequest<List<SkillDto>>
{
    private readonly ArctiqDbContext _db;

    public ListSkillsEndpoint(ArctiqDbContext db)
    {
        _db = db;
    }

    public override void Configure()
    {
        Get("/api/skills");
        AllowAnonymous();
        Options(x => x.WithTags("Skills"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var skills = await _db.Skills
            .Where(s => !s.IsDeleted)
            .Include(s => s.Repository)
            .Include(s => s.EvalSuite).ThenInclude(es => es!.Cases).ThenInclude(c => c.Assertions)
            .OrderBy(s => s.Name)
            .Select(s => new SkillDto
            {
                Id = s.Id,
                Name = s.Name,
                Slug = s.Slug,
                Description = s.Description,
                RepositoryId = s.RepositoryId,
                RepositoryName = s.Repository.DisplayName,
                LatestVersionId = s.LatestVersionId,
                EvalCaseCount = s.EvalSuite != null ? s.EvalSuite.Cases.Count : 0,
                AssertionCount = s.EvalSuite != null ? s.EvalSuite.Cases.SelectMany(c => c.Assertions).Count() : 0,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt,
            })
            .ToListAsync(ct);

        await SendAsync(skills, cancellation: ct);
    }
}

public record SkillDto
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Slug { get; init; }
    public string? Description { get; init; }
    public Guid RepositoryId { get; init; }
    public string? RepositoryName { get; init; }
    public Guid? LatestVersionId { get; init; }
    public int EvalCaseCount { get; init; }
    public int AssertionCount { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
