using Arctiq.API.Data;
using Arctiq.API.Services.Crypto;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Repositories;

public class UpdateRepositoryEndpoint : Endpoint<UpdateRepositoryRequest, RepositoryDto>
{
    private readonly ArctiqDbContext _db;
    private readonly EncryptionService _crypto;

    public UpdateRepositoryEndpoint(ArctiqDbContext db, EncryptionService crypto)
    {
        _db = db;
        _crypto = crypto;
    }

    public override void Configure()
    {
        Put("/api/repositories/{id}");
        AllowAnonymous();
        Options(x => x.WithTags("Repositories"));
    }

    public override async Task HandleAsync(UpdateRepositoryRequest req, CancellationToken ct)
    {
        var id = Route<Guid>("id");
        var repo = await _db.Repositories.FirstOrDefaultAsync(r => r.Id == id, ct);

        if (repo is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }

        repo.DisplayName = req.DisplayName ?? repo.DisplayName;
        repo.Url = req.Url ?? repo.Url;
        repo.Organization = req.Organization ?? repo.Organization;
        repo.DefaultBranch = req.DefaultBranch ?? repo.DefaultBranch;
        repo.SkillsPath = req.SkillsPath ?? repo.SkillsPath;
        repo.Description = req.Description ?? repo.Description;

        if (req.IsPrivate.HasValue)
            repo.IsPrivate = req.IsPrivate.Value;

        if (req.Stars.HasValue)
            repo.Stars = req.Stars.Value;

        if (!string.IsNullOrEmpty(req.Token))
            repo.EncryptedToken = _crypto.Encrypt(req.Token);

        await _db.SaveChangesAsync(ct);

        await SendAsync(RepositoryDto.FromEntity(repo), cancellation: ct);
    }
}

public record UpdateRepositoryRequest
{
    public string? DisplayName { get; init; }
    public string? Url { get; init; }
    public string? Organization { get; init; }
    public string? DefaultBranch { get; init; }
    public string? SkillsPath { get; init; }
    public string? Token { get; init; }
    public string? Description { get; init; }
    public bool? IsPrivate { get; init; }
    public int? Stars { get; init; }
}
