using Arctiq.API.Data;
using Arctiq.API.Services.Crypto;
using Arctiq.API.Services.Providers;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Providers;

public record UpdateProviderRequest
{
    public string? DisplayName { get; init; }
    public string? ApiKey { get; init; }
    public string? BaseUrl { get; init; }
}

public class UpdateProviderEndpoint : Endpoint<UpdateProviderRequest, ProviderDto>
{
    private readonly ArctiqDbContext _db;
    private readonly EncryptionService _crypto;
    private readonly ProviderConnectivityService _connectivity;

    public UpdateProviderEndpoint(ArctiqDbContext db, EncryptionService crypto, ProviderConnectivityService connectivity)
    {
        _db = db;
        _crypto = crypto;
        _connectivity = connectivity;
    }

    public override void Configure()
    {
        Put("/api/providers/{id}");
        AllowAnonymous();
        Options(x => x.WithTags("Providers"));
    }

    public override async Task HandleAsync(UpdateProviderRequest req, CancellationToken ct)
    {
        var id = Route<Guid>("id");
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (provider is null) { await SendNotFoundAsync(ct); return; }

        bool recheck = req.ApiKey is not null || req.BaseUrl is not null;

        if (req.DisplayName is not null) provider.DisplayName = req.DisplayName;
        if (req.ApiKey is not null) provider.EncryptedApiKey = _crypto.Encrypt(req.ApiKey);
        if (req.BaseUrl is not null) provider.BaseUrl = req.BaseUrl;

        if (recheck)
        {
            var plainKey = req.ApiKey
                ?? (provider.EncryptedApiKey is not null ? _crypto.Decrypt(provider.EncryptedApiKey) : null);
            var check = await _connectivity.CheckAsync(provider.ProviderType, plainKey, provider.BaseUrl, ct);
            provider.Status = check.Status;
            provider.StatusMessage = check.Message;
        }

        await _db.SaveChangesAsync(ct);
        await SendAsync(ListProvidersEndpoint.ToDto(provider, _crypto), cancellation: ct);
    }
}
