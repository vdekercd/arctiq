using Arctiq.API.Data;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Repositories;

public class ListRepositoriesEndpoint : EndpointWithoutRequest<List<RepositoryDto>>
{
    private readonly ArctiqDbContext _db;
    public ListRepositoriesEndpoint(ArctiqDbContext db) => _db = db;

    public override void Configure()
    {
        Get("/api/repositories");
        AllowAnonymous();
        Options(x => x.WithTags("Repositories"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var query = _db.Repositories.AsQueryable();

        var provider = Query<string>("provider", isRequired: false);
        if (!string.IsNullOrEmpty(provider))
            query = query.Where(r => r.Provider == provider);

        var repos = await query
            .OrderByDescending(r => r.UpdatedAt)
            .ToListAsync(ct);

        var dtos = repos.Select(RepositoryDto.FromEntity).ToList();

        await SendAsync(dtos, cancellation: ct);
    }
}

public record RepositoryDto
{
    public Guid Id { get; init; }
    public required string Provider { get; init; }
    public required string DisplayName { get; init; }
    public required string Url { get; init; }
    public string? Organization { get; init; }
    public string? DefaultBranch { get; init; }
    public string? SkillsPath { get; init; }
    public required string Status { get; init; }
    public string? Description { get; init; }
    public bool IsPrivate { get; init; }
    public int? Stars { get; init; }
    public bool HasToken { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }

    public static RepositoryDto FromEntity(Data.Entities.Repository r) => new()
    {
        Id = r.Id,
        Provider = r.Provider,
        DisplayName = r.DisplayName,
        Url = r.Url,
        Organization = r.Organization,
        DefaultBranch = r.DefaultBranch,
        SkillsPath = r.SkillsPath,
        Status = r.Status,
        Description = r.Description,
        IsPrivate = r.IsPrivate,
        Stars = r.Stars,
        HasToken = r.EncryptedToken != null,
        CreatedAt = r.CreatedAt,
        UpdatedAt = r.UpdatedAt,
    };
}
