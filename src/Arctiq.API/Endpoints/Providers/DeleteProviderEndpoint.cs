using Arctiq.API.Data;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Providers;

public class DeleteProviderEndpoint : EndpointWithoutRequest
{
    private readonly ArctiqDbContext _db;

    public DeleteProviderEndpoint(ArctiqDbContext db) => _db = db;

    public override void Configure()
    {
        Delete("/api/providers/{id}");
        AllowAnonymous();
        Options(x => x.WithTags("Providers"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id = Route<Guid>("id");
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (provider is null) { await SendNotFoundAsync(ct); return; }

        _db.Providers.Remove(provider);
        await _db.SaveChangesAsync(ct);
        await SendNoContentAsync(ct);
    }
}
