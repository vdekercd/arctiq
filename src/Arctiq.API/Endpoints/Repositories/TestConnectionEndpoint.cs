using System.Diagnostics;
using Arctiq.API.Data;
using Arctiq.API.Services.Crypto;
using Arctiq.API.Services.Git;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Endpoints.Repositories;

public class TestConnectionEndpoint : Endpoint<TestConnectionRequest, TestConnectionResponse>
{
    private readonly ArctiqDbContext _db;
    private readonly EncryptionService _crypto;
    private readonly ILogger<TestConnectionEndpoint> _logger;

    public TestConnectionEndpoint(ArctiqDbContext db, EncryptionService crypto, ILogger<TestConnectionEndpoint> logger)
    {
        _db = db;
        _crypto = crypto;
        _logger = logger;
    }

    public override void Configure()
    {
        Post("/api/repositories/test");
        AllowAnonymous();
        Options(x => x.WithTags("Repositories"));
    }

    public override async Task HandleAsync(TestConnectionRequest req, CancellationToken ct)
    {
        // Resolve token: use provided token, or fall back to stored encrypted token
        string? token = req.Token;

        if (string.IsNullOrEmpty(token) && req.RepositoryId.HasValue)
        {
            var repo = await _db.Repositories.FirstOrDefaultAsync(r => r.Id == req.RepositoryId.Value, ct);
            if (repo?.EncryptedToken is not null)
                token = _crypto.Decrypt(repo.EncryptedToken);
        }

        if (string.IsNullOrEmpty(token))
        {
            await SendAsync(new TestConnectionResponse
            {
                Success = false,
                Message = "No token provided.",
            }, cancellation: ct);
            return;
        }

        if (string.IsNullOrEmpty(req.Url))
        {
            await SendAsync(new TestConnectionResponse
            {
                Success = false,
                Message = "No repository URL provided.",
            }, cancellation: ct);
            return;
        }

        try
        {
            var authUrl = GitProviderService.BuildAuthenticatedUrl(req.Url, req.Provider ?? "github", token);

            _logger.LogInformation("Testing git connection — provider={Provider}, url={Url}", req.Provider, req.Url);

            var (success, output) = await RunGitLsRemote(authUrl, ct);

            _logger.LogInformation("git ls-remote result: success={Success}", success);
            if (!success)
                _logger.LogWarning("git ls-remote stderr: {Output}", output);

            // Update repo status in DB if we have a repository ID
            if (req.RepositoryId.HasValue)
            {
                var repo = await _db.Repositories.FirstOrDefaultAsync(r => r.Id == req.RepositoryId.Value, ct);
                if (repo is not null)
                {
                    repo.Status = success ? Data.Entities.RepositoryStatus.Connected : Data.Entities.RepositoryStatus.Error;
                    await _db.SaveChangesAsync(ct);
                }
            }

            await SendAsync(new TestConnectionResponse
            {
                Success = success,
                Message = success
                    ? "Connection successful."
                    : $"Could not reach the repository. {GitProviderService.SanitizeOutput(output)}",
            }, cancellation: ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Test connection failed for url={Url}", req.Url);

            await SendAsync(new TestConnectionResponse
            {
                Success = false,
                Message = $"Connection failed: {ex.Message}",
            }, cancellation: ct);
        }
    }

    private static async Task<(bool Success, string Output)> RunGitLsRemote(string authenticatedUrl, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = $"ls-remote --heads \"{authenticatedUrl}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        psi.Environment["GIT_TERMINAL_PROMPT"] = "0";

        using var process = new Process { StartInfo = psi };
        process.Start();

        var stdout = await process.StandardOutput.ReadToEndAsync(ct);
        var stderr = await process.StandardError.ReadToEndAsync(ct);

        var exited = process.WaitForExit(15_000);
        if (!exited)
        {
            process.Kill();
            return (false, "Connection timed out after 15 seconds.");
        }

        var success = process.ExitCode == 0;
        var output = success ? stdout : stderr;

        return (success, output.Trim());
    }

}

public record TestConnectionRequest
{
    public Guid? RepositoryId { get; init; }
    public string? Provider { get; init; }
    public string? Url { get; init; }
    public string? Token { get; init; }
}

public record TestConnectionResponse
{
    public bool Success { get; init; }
    public required string Message { get; init; }
}
