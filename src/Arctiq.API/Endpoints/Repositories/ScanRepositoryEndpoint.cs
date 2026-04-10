using Arctiq.API.Services.Scanning;
using FastEndpoints;

namespace Arctiq.API.Endpoints.Repositories;

public class ScanRepositoryEndpoint : EndpointWithoutRequest<ScanRepositoryResponse>
{
    private readonly RepositoryScanService _scanner;

    public ScanRepositoryEndpoint(RepositoryScanService scanner)
    {
        _scanner = scanner;
    }

    public override void Configure()
    {
        Post("/api/repositories/{id}/scan");
        AllowAnonymous();
        Options(x => x.WithTags("Repositories"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id = Route<Guid>("id");

        try
        {
            var result = await _scanner.ScanAsync(id, ct);

            await SendAsync(new ScanRepositoryResponse
            {
                SkillsFound = result.SkillsFound,
                SkillsImported = result.SkillsImported,
                SkillsUpdated = result.SkillsUpdated,
                Errors = result.Errors,
            }, cancellation: ct);
        }
        catch (KeyNotFoundException)
        {
            await SendNotFoundAsync(ct);
        }
        catch (InvalidOperationException ex)
        {
            ThrowError(ex.Message);
        }
    }
}

public record ScanRepositoryResponse
{
    public int SkillsFound { get; init; }
    public int SkillsImported { get; init; }
    public int SkillsUpdated { get; init; }
    public List<string> Errors { get; init; } = [];
}
