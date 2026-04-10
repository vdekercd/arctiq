using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using Arctiq.API.Services.Eval;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Runs;

public class RestartRunCaseEndpoint : EndpointWithoutRequest<RunDto>
{
    private readonly ArctiqDbContext _db;
    private readonly RunExecutionQueue _queue;

    public RestartRunCaseEndpoint(ArctiqDbContext db, RunExecutionQueue queue)
    {
        _db = db;
        _queue = queue;
    }

    public override void Configure()
    {
        Post("/api/runs/{id}/cases/{caseId}/restart");
        AllowAnonymous();
        Options(x => x.WithTags("Runs"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id     = Route<Guid>("id");
        var caseId = Route<Guid>("caseId");

        var run = await _db.Runs
            .Include(r => r.Skill)
            .Include(r => r.Provider)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

        if (run is null) { await SendNotFoundAsync(ct); return; }

        var caseResult = await _db.RunCaseResults
            .FirstOrDefaultAsync(r => r.RunId == id && r.CaseId == caseId, ct);

        if (caseResult is null) { await SendNotFoundAsync(ct); return; }

        caseResult.Status       = CaseResultStatus.Pending;
        caseResult.ErrorMessage = null;

        if (run.Status != RunStatus.Running)
        {
            run.Status = RunStatus.Running;
            await _db.SaveChangesAsync(ct);
            _queue.Enqueue(id);
        }
        else
        {
            await _db.SaveChangesAsync(ct);
        }

        await SendAsync(ListRunsEndpoint.ToDto(run), cancellation: ct);
    }
}
