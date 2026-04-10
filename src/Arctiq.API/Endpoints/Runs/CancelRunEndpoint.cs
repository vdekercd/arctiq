using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Runs;

public class CancelRunEndpoint : EndpointWithoutRequest<RunDto>
{
    private readonly ArctiqDbContext _db;

    public CancelRunEndpoint(ArctiqDbContext db) => _db = db;

    public override void Configure()
    {
        Post("/api/runs/{id}/cancel");
        AllowAnonymous();
        Options(x => x.WithTags("Runs"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id = Route<Guid>("id");
        var run = await _db.Runs
            .Include(r => r.Skill)
            .Include(r => r.Provider)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

        if (run is null) { await SendNotFoundAsync(ct); return; }

        run.Status = RunStatus.Draft;
        await _db.SaveChangesAsync(ct);
        await SendAsync(ListRunsEndpoint.ToDto(run), cancellation: ct);
    }
}
