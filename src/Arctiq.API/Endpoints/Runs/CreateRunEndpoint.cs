using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Runs;

public record CreateRunRequest
{
    public Guid SkillId { get; init; }
    public Guid ProviderId { get; init; }
    public required string Model { get; init; }
}

public class CreateRunEndpoint : Endpoint<CreateRunRequest, RunDto>
{
    private readonly ArctiqDbContext _db;

    public CreateRunEndpoint(ArctiqDbContext db) => _db = db;

    public override void Configure()
    {
        Post("/api/runs");
        AllowAnonymous();
        Options(x => x.WithTags("Runs"));
    }

    public override async Task HandleAsync(CreateRunRequest req, CancellationToken ct)
    {
        var skill = await _db.Skills.FirstOrDefaultAsync(s => s.Id == req.SkillId, ct);
        if (skill is null) { await SendNotFoundAsync(ct); return; }

        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.Id == req.ProviderId, ct);
        if (provider is null) { await SendNotFoundAsync(ct); return; }

        var run = new Run
        {
            Id = Guid.NewGuid(),
            SkillId = req.SkillId,
            Skill = skill,
            ProviderId = req.ProviderId,
            Provider = provider,
            Model = req.Model,
            Status = RunStatus.Draft,
        };

        _db.Runs.Add(run);
        await _db.SaveChangesAsync(ct);

        await SendAsync(ListRunsEndpoint.ToDto(run), StatusCodes.Status201Created, ct);
    }
}
