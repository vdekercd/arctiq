using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using Arctiq.API.Services.Crypto;
using FastEndpoints;

namespace Arctiq.API.Endpoints.Repositories;

public class CreateRepositoryEndpoint : Endpoint<CreateRepositoryRequest, RepositoryDto>
{
    private readonly ArctiqDbContext _db;
    private readonly EncryptionService _crypto;

    public CreateRepositoryEndpoint(ArctiqDbContext db, EncryptionService crypto)
    {
        _db = db;
        _crypto = crypto;
    }

    public override void Configure()
    {
        Post("/api/repositories");
        AllowAnonymous();
        Options(x => x.WithTags("Repositories"));
    }

    public override async Task HandleAsync(CreateRepositoryRequest req, CancellationToken ct)
    {
        var repo = new Repository
        {
            Id = Guid.NewGuid(),
            Provider = req.Provider,
            DisplayName = req.DisplayName,
            Url = req.Url,
            Organization = req.Organization,
            DefaultBranch = req.DefaultBranch ?? "main",
            SkillsPath = req.SkillsPath,
            Description = req.Description,
            IsPrivate = req.IsPrivate,
            Stars = req.Stars,
            Status = Data.Entities.RepositoryStatus.Pending,
        };

        if (!string.IsNullOrEmpty(req.Token))
            repo.EncryptedToken = _crypto.Encrypt(req.Token);

        _db.Repositories.Add(repo);
        await _db.SaveChangesAsync(ct);

        await SendCreatedAtAsync<GetRepositoryEndpoint>(
            new { id = repo.Id },
            RepositoryDto.FromEntity(repo),
            cancellation: ct);
    }
}

public record CreateRepositoryRequest
{
    public required string Provider { get; init; }
    public required string DisplayName { get; init; }
    public required string Url { get; init; }
    public string? Organization { get; init; }
    public string? DefaultBranch { get; init; }
    public string? SkillsPath { get; init; }
    public string? Token { get; init; }
    public string? Description { get; init; }
    public bool IsPrivate { get; init; }
    public int? Stars { get; init; }
}
