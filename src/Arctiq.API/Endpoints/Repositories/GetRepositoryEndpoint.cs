using Arctiq.API.Data;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Repositories;

public class GetRepositoryEndpoint : EndpointWithoutRequest<RepositoryDto>
{
    private readonly ArctiqDbContext _db;
    public GetRepositoryEndpoint(ArctiqDbContext db) => _db = db;

    public override void Configure()
    {
        Get("/api/repositories/{id}");
        AllowAnonymous();
        Options(x => x.WithTags("Repositories"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id = Route<Guid>("id");

        var entity = await _db.Repositories.FirstOrDefaultAsync(r => r.Id == id, ct);

        if (entity is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }

        await SendAsync(RepositoryDto.FromEntity(entity), cancellation: ct);
    }
}
