using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Runs;

public class ListRunsEndpoint : EndpointWithoutRequest<List<RunDto>>
{
    private readonly ArctiqDbContext _db;

    public ListRunsEndpoint(ArctiqDbContext db) => _db = db;

    public override void Configure()
    {
        Get("/api/runs");
        AllowAnonymous();
        Options(x => x.WithTags("Runs"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var runs = await _db.Runs
            .Include(r => r.Skill).ThenInclude(s => s.Versions)
            .Include(r => r.Provider)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        var runIds = runs.Select(r => r.Id).ToList();
        var stats = await _db.RunCaseResults
            .Where(rc => runIds.Contains(rc.RunId))
            .GroupBy(rc => rc.RunId)
            .Select(g => new
            {
                RunId = g.Key,
                AvgScore = g.Where(rc => rc.Score != null).Average(rc => (double?)rc.Score),
                TotalCost = (double?)g.Sum(rc => rc.CostDollars ?? 0),
            })
            .ToDictionaryAsync(x => x.RunId, ct);

        var dtos = runs.Select(r =>
        {
            stats.TryGetValue(r.Id, out var s);
            var latestVersion = r.Skill.LatestVersionId is not null
                ? r.Skill.Versions.FirstOrDefault(v => v.Id == r.Skill.LatestVersionId)
                : r.Skill.Versions.OrderByDescending(v => v.VersionNumber).FirstOrDefault();
            return new RunDto
            {
                Id = r.Id,
                SkillId = r.SkillId,
                SkillName = r.Skill.Name,
                SkillVersion = latestVersion?.VersionNumber,
                ProviderId = r.ProviderId,
                ProviderName = r.Provider.DisplayName,
                Model = r.Model,
                Status = r.Status,
                Score = s?.AvgScore,
                TotalCostDollars = s?.TotalCost,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt,
            };
        }).ToList();

        await SendAsync(dtos, cancellation: ct);
    }

    internal static RunDto ToDto(Run r) => new()
    {
        Id = r.Id,
        SkillId = r.SkillId,
        SkillName = r.Skill.Name,
        ProviderId = r.ProviderId,
        ProviderName = r.Provider.DisplayName,
        Model = r.Model,
        Status = r.Status,
        CreatedAt = r.CreatedAt,
        UpdatedAt = r.UpdatedAt,
    };
}
