using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using Arctiq.API.Services.Crypto;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Providers;

public class ListProvidersEndpoint : EndpointWithoutRequest<List<ProviderDto>>
{
    private readonly ArctiqDbContext _db;
    private readonly EncryptionService _crypto;

    public ListProvidersEndpoint(ArctiqDbContext db, EncryptionService crypto)
    {
        _db = db;
        _crypto = crypto;
    }

    public override void Configure()
    {
        Get("/api/providers");
        AllowAnonymous();
        Options(x => x.WithTags("Providers"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var providers = await _db.Providers.OrderBy(p => p.CreatedAt).ToListAsync(ct);
        await SendAsync(providers.Select(p => ToDto(p, _crypto)).ToList(), cancellation: ct);
    }

    internal static ProviderDto ToDto(Provider p, EncryptionService crypto) => new()
    {
        Id = p.Id,
        ProviderType = p.ProviderType,
        DisplayName = p.DisplayName,
        MaskedApiKey = p.EncryptedApiKey is not null ? MaskKey(crypto.Decrypt(p.EncryptedApiKey)) : null,
        BaseUrl = p.BaseUrl,
        Status = p.Status,
        StatusMessage = p.StatusMessage,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt,
    };

    private static string MaskKey(string key)
    {
        if (key.Length <= 8) return "••••";
        return key[..Math.Min(8, key.Length)] + "••••";
    }
}
