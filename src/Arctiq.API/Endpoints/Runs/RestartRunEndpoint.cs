using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using Arctiq.API.Services.Eval;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Runs;

public class RestartRunEndpoint : EndpointWithoutRequest<RunDto>
{
    private readonly ArctiqDbContext _db;
    private readonly RunExecutionQueue _queue;

    public RestartRunEndpoint(ArctiqDbContext db, RunExecutionQueue queue)
    {
        _db = db;
        _queue = queue;
    }

    public override void Configure()
    {
        Post("/api/runs/{id}/restart");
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

        var staleResults = await _db.RunCaseResults
            .Where(r => r.RunId == id && r.Status != CaseResultStatus.Done)
            .ToListAsync(ct);

        foreach (var result in staleResults)
        {
            result.Status = CaseResultStatus.Pending;
            result.ErrorMessage = null;
        }

        run.Status = RunStatus.Running;
        await _db.SaveChangesAsync(ct);

        _queue.Enqueue(id);

        await SendAsync(ListRunsEndpoint.ToDto(run), cancellation: ct);
    }
}
