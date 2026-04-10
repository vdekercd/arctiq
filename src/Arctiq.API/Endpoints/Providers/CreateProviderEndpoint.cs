using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using Arctiq.API.Services.Crypto;
using Arctiq.API.Services.Providers;
using FastEndpoints;

namespace Arctiq.API.Endpoints.Providers;

public record CreateProviderRequest
{
    public required string ProviderType { get; init; }
    public required string DisplayName { get; init; }
    public string? ApiKey { get; init; }
    public string? BaseUrl { get; init; }
}

public class CreateProviderEndpoint : Endpoint<CreateProviderRequest, ProviderDto>
{
    private readonly ArctiqDbContext _db;
    private readonly EncryptionService _crypto;
    private readonly ProviderConnectivityService _connectivity;

    public CreateProviderEndpoint(ArctiqDbContext db, EncryptionService crypto, ProviderConnectivityService connectivity)
    {
        _db = db;
        _crypto = crypto;
        _connectivity = connectivity;
    }

    public override void Configure()
    {
        Post("/api/providers");
        AllowAnonymous();
        Options(x => x.WithTags("Providers"));
    }

    public override async Task HandleAsync(CreateProviderRequest req, CancellationToken ct)
    {
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = req.ProviderType,
            DisplayName = req.DisplayName,
            EncryptedApiKey = req.ApiKey is not null ? _crypto.Encrypt(req.ApiKey) : null,
            BaseUrl = req.BaseUrl,
            Status = ProviderStatus.Pending,
        };

        _db.Providers.Add(provider);
        await _db.SaveChangesAsync(ct);

        var check = await _connectivity.CheckAsync(provider.ProviderType, req.ApiKey, provider.BaseUrl, ct);
        provider.Status = check.Status;
        provider.StatusMessage = check.Message;
        await _db.SaveChangesAsync(ct);

        await SendAsync(ListProvidersEndpoint.ToDto(provider, _crypto), StatusCodes.Status201Created, ct);
    }
}
