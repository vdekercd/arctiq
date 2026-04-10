using Arctiq.API.Data;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Runs;

public record UpdateRunRequest
{
    public Guid? SkillId { get; init; }
    public Guid? ProviderId { get; init; }
    public string? Model { get; init; }
}

public class UpdateRunEndpoint : Endpoint<UpdateRunRequest, RunDto>
{
    private readonly ArctiqDbContext _db;

    public UpdateRunEndpoint(ArctiqDbContext db) => _db = db;

    public override void Configure()
    {
        Put("/api/runs/{id}");
        AllowAnonymous();
        Options(x => x.WithTags("Runs"));
    }

    public override async Task HandleAsync(UpdateRunRequest req, CancellationToken ct)
    {
        var id = Route<Guid>("id");
        var run = await _db.Runs
            .Include(r => r.Skill)
            .Include(r => r.Provider)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

        if (run is null) { await SendNotFoundAsync(ct); return; }

        if (req.SkillId.HasValue)
        {
            var skill = await _db.Skills.FirstOrDefaultAsync(s => s.Id == req.SkillId.Value, ct);
            if (skill is null) { await SendNotFoundAsync(ct); return; }
            run.SkillId = skill.Id;
            run.Skill = skill;
        }

        if (req.ProviderId.HasValue)
        {
            var provider = await _db.Providers.FirstOrDefaultAsync(p => p.Id == req.ProviderId.Value, ct);
            if (provider is null) { await SendNotFoundAsync(ct); return; }
            run.ProviderId = provider.Id;
            run.Provider = provider;
        }

        if (req.Model is not null) run.Model = req.Model;

        await _db.SaveChangesAsync(ct);
        await SendAsync(ListRunsEndpoint.ToDto(run), cancellation: ct);
    }
}
