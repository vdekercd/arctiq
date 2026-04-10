using Arctiq.API.Data;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Repositories;

public class DeleteRepositoryEndpoint : EndpointWithoutRequest
{
    private readonly ArctiqDbContext _db;
    public DeleteRepositoryEndpoint(ArctiqDbContext db) => _db = db;

    public override void Configure()
    {
        Delete("/api/repositories/{id}");
        AllowAnonymous();
        Options(x => x.WithTags("Repositories"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id = Route<Guid>("id");
        var deleted = await _db.Repositories.Where(r => r.Id == id).ExecuteDeleteAsync(ct);

        if (deleted == 0)
        {
            await SendNotFoundAsync(ct);
            return;
        }

        await SendNoContentAsync(ct);
    }
}
