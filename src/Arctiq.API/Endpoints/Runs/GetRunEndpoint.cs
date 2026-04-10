using System.Text.Json;
using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Runs;

public class GetRunEndpoint : EndpointWithoutRequest<RunDetailDto>
{
    private readonly ArctiqDbContext _db;

    public GetRunEndpoint(ArctiqDbContext db) => _db = db;

    public override void Configure()
    {
        Get("/api/runs/{id}");
        AllowAnonymous();
        Options(x => x.WithTags("Runs"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id = Route<Guid>("id");
        var run = await _db.Runs
            .Include(r => r.Skill).ThenInclude(s => s.EvalSuite!).ThenInclude(es => es.Cases)
            .Include(r => r.Skill).ThenInclude(s => s.Versions)
            .Include(r => r.Provider)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

        if (run is null) { await SendNotFoundAsync(ct); return; }

        var results = await _db.RunCaseResults
            .Where(r => r.RunId == id)
            .ToDictionaryAsync(r => r.CaseId, ct);

        var cases = run.Skill.EvalSuite?.Cases
            .OrderBy(c => c.DisplayOrder)
            .Select(c =>
            {
                results.TryGetValue(c.Id, out var result);
                var assertionResults = result?.AssertionResultsJson is not null
                    ? JsonSerializer.Deserialize<List<AssertionResultDto>>(result.AssertionResultsJson) ?? []
                    : [];

                return new RunCaseDto
                {
                    Id           = c.Id,
                    Name         = c.Name ?? $"Case {c.DisplayOrder + 1}",
                    DisplayOrder = c.DisplayOrder,
                    CaseStatus   = result?.Status ?? CaseResultStatus.Pending,
                    Score        = result?.Score,
                    LatencySeconds = result?.LatencySeconds,
                    CostDollars  = result?.CostDollars,
                    Assertions   = assertionResults,
                    Prompt       = c.Prompt,
                    LlmResponse  = result?.LlmResponse,
                    Files        = c.Files,
                    ErrorMessage = result?.ErrorMessage,
                };
            })
            .ToList() ?? [];

        var latestVersion = run.Skill.LatestVersionId is not null
            ? run.Skill.Versions.FirstOrDefault(v => v.Id == run.Skill.LatestVersionId)
            : run.Skill.Versions.OrderByDescending(v => v.VersionNumber).FirstOrDefault();

        var dto = new RunDetailDto
        {
            Id = run.Id,
            SkillId = run.SkillId,
            SkillName = run.Skill.Name,
            ProviderId = run.ProviderId,
            ProviderName = run.Provider.DisplayName,
            Model = run.Model,
            Status = run.Status,
            CreatedAt = run.CreatedAt,
            UpdatedAt = run.UpdatedAt,
            Cases = cases,
            SkillContent = latestVersion?.SkillMdBody,
        };

        await SendAsync(dto, cancellation: ct);
    }
}
