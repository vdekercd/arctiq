using System.Diagnostics;
using Arctiq.API.Data.Entities;

namespace Arctiq.API.Services.Git;

public record GitEntry(string Name, string Path, bool IsDirectory);

/// <summary>
/// A handle to a local shallow clone. Dispose to delete the temp directory.
/// </summary>
public sealed class GitCloneHandle : IDisposable
{
    public string WorkingDirectory { get; }
    private bool _disposed;

    internal GitCloneHandle(string workingDirectory)
    {
        WorkingDirectory = workingDirectory;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        GitProviderService.TryDeleteDirectory(WorkingDirectory);
    }
}

public class GitProviderService
{
    private readonly ILogger<GitProviderService> _logger;

    public GitProviderService(ILogger<GitProviderService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Creates a shallow clone of the repository. The returned handle must be disposed to clean up.
    /// Use ListDirectoryInClone / FetchFileFromClone to operate on the clone.
    /// </summary>
    public async Task<GitCloneHandle?> CloneRepositoryAsync(Repository repo, string token, CancellationToken ct)
    {
        var authUrl = BuildAuthenticatedUrl(repo.Url, repo.Provider, token);
        var branch = repo.DefaultBranch ?? "main";
        var tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"arctiq-scan-{Guid.NewGuid():N}");

        Directory.CreateDirectory(tempDir);

        var (ok, output) = await RunGit($"clone --depth 1 --filter=blob:none --branch {branch} \"{authUrl}\" .", tempDir, ct);
        if (!ok)
        {
            _logger.LogWarning("git clone failed: {Output}", SanitizeOutput(output));
            TryDeleteDirectory(tempDir);
            return null;
        }

        _logger.LogInformation("Cloned repository to {TempDir}", tempDir);
        return new GitCloneHandle(tempDir);
    }

    /// <summary>
    /// Lists files and directories at the given path inside an existing clone.
    /// </summary>
    public List<GitEntry> ListDirectoryInClone(GitCloneHandle clone, string path)
    {
        var treePath = string.IsNullOrEmpty(path) ? "" : path.TrimStart('/');
        var targetDir = string.IsNullOrEmpty(treePath)
            ? clone.WorkingDirectory
            : System.IO.Path.Combine(clone.WorkingDirectory, treePath.Replace('/', System.IO.Path.DirectorySeparatorChar));

        if (!Directory.Exists(targetDir))
        {
            _logger.LogWarning("Directory not found in clone: {Path}", treePath);
            return [];
        }

        var entries = new List<GitEntry>();

        foreach (var dir in Directory.GetDirectories(targetDir))
        {
            var name = System.IO.Path.GetFileName(dir);
            if (name.StartsWith('.')) continue;
            var relativePath = string.IsNullOrEmpty(treePath) ? name : $"{treePath}/{name}";
            entries.Add(new GitEntry(name, relativePath, true));
        }

        foreach (var file in Directory.GetFiles(targetDir))
        {
            var name = System.IO.Path.GetFileName(file);
            if (name.StartsWith('.')) continue;
            var relativePath = string.IsNullOrEmpty(treePath) ? name : $"{treePath}/{name}";
            entries.Add(new GitEntry(name, relativePath, false));
        }

        _logger.LogInformation("Listed {Count} entries at path '{Path}'", entries.Count, treePath);
        return entries;
    }

    /// <summary>
    /// Reads a file from an existing clone.
    /// </summary>
    public async Task<string?> FetchFileFromClone(GitCloneHandle clone, string filePath, CancellationToken ct)
    {
        var cleanPath = filePath.TrimStart('/');
        var localPath = System.IO.Path.Combine(
            clone.WorkingDirectory,
            cleanPath.Replace('/', System.IO.Path.DirectorySeparatorChar));

        if (!File.Exists(localPath))
        {
            _logger.LogDebug("File not found in clone: {Path}", cleanPath);
            return null;
        }

        var content = await File.ReadAllTextAsync(localPath, ct);
        _logger.LogDebug("Read file from clone: {Path} ({Length} chars)", cleanPath, content.Length);
        return content;
    }

    /// <summary>
    /// Lists files and directories at the given path inside the repository using git commands.
    /// Uses a shallow clone to only fetch the target directory.
    /// </summary>
    public async Task<List<GitEntry>> ListDirectoryAsync(Repository repo, string token, string path, CancellationToken ct)
    {
        var authUrl = BuildAuthenticatedUrl(repo.Url, repo.Provider, token);
        var branch = repo.DefaultBranch ?? "main";

        var treePath = string.IsNullOrEmpty(path) ? "" : path.TrimStart('/');
        var tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"arctiq-scan-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(tempDir);

            // Shallow clone with no checkout
            var (cloneOk, cloneOut) = await RunGit($"clone --depth 1 --no-checkout --filter=blob:none --branch {branch} \"{authUrl}\" .", tempDir, ct);
            if (!cloneOk)
            {
                _logger.LogWarning("git clone failed: {Output}", SanitizeOutput(cloneOut));
                return [];
            }

            // Enable sparse checkout and set the path
            if (!string.IsNullOrEmpty(treePath))
            {
                await RunGit("sparse-checkout init --cone", tempDir, ct);
                await RunGit($"sparse-checkout set \"{treePath}\"", tempDir, ct);
            }

            // Checkout the branch
            await RunGit($"checkout {branch}", tempDir, ct);

            // List the target directory on the filesystem
            var targetDir = string.IsNullOrEmpty(treePath)
                ? tempDir
                : System.IO.Path.Combine(tempDir, treePath.Replace('/', System.IO.Path.DirectorySeparatorChar));

            if (!Directory.Exists(targetDir))
            {
                _logger.LogWarning("Directory not found after checkout: {Path}", treePath);
                return [];
            }

            var entries = new List<GitEntry>();

            foreach (var dir in Directory.GetDirectories(targetDir))
            {
                var name = System.IO.Path.GetFileName(dir);
                if (name.StartsWith('.')) continue;
                var relativePath = string.IsNullOrEmpty(treePath) ? name : $"{treePath}/{name}";
                entries.Add(new GitEntry(name, relativePath, true));
            }

            foreach (var file in Directory.GetFiles(targetDir))
            {
                var name = System.IO.Path.GetFileName(file);
                if (name.StartsWith('.')) continue;
                var relativePath = string.IsNullOrEmpty(treePath) ? name : $"{treePath}/{name}";
                entries.Add(new GitEntry(name, relativePath, false));
            }

            _logger.LogInformation("Listed {Count} entries at path '{Path}'", entries.Count, treePath);
            return entries;
        }
        finally
        {
            TryDeleteDirectory(tempDir);
        }
    }

    /// <summary>
    /// Fetches a file's content from the repository.
    /// </summary>
    public async Task<string?> FetchFileAsync(Repository repo, string token, string filePath, CancellationToken ct)
    {
        var authUrl = BuildAuthenticatedUrl(repo.Url, repo.Provider, token);
        var branch = repo.DefaultBranch ?? "main";

        var tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"arctiq-fetch-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(tempDir);

            var cleanPath = filePath.TrimStart('/');

            // Shallow clone with sparse checkout for just the file
            var (cloneOk, cloneOut) = await RunGit($"clone --depth 1 --no-checkout --filter=blob:none --branch {branch} \"{authUrl}\" .", tempDir, ct);
            if (!cloneOk)
            {
                _logger.LogWarning("git clone failed for file fetch: {Output}", SanitizeOutput(cloneOut));
                return null;
            }

            await RunGit("sparse-checkout init --cone", tempDir, ct);

            // Sparse checkout needs the parent directory
            var parentDir = System.IO.Path.GetDirectoryName(cleanPath)?.Replace('\\', '/') ?? "";
            if (!string.IsNullOrEmpty(parentDir))
                await RunGit($"sparse-checkout set \"{parentDir}\"", tempDir, ct);

            await RunGit($"checkout {branch}", tempDir, ct);

            var localPath = System.IO.Path.Combine(tempDir, cleanPath.Replace('/', System.IO.Path.DirectorySeparatorChar));

            if (!File.Exists(localPath))
            {
                _logger.LogDebug("File not found: {Path}", cleanPath);
                return null;
            }

            var content = await File.ReadAllTextAsync(localPath, ct);
            _logger.LogDebug("Fetched file: {Path} ({Length} chars)", cleanPath, content.Length);
            return content;
        }
        finally
        {
            TryDeleteDirectory(tempDir);
        }
    }

    public static string BuildAuthenticatedUrl(string repoUrl, string provider, string token)
    {
        var uri = new Uri(repoUrl);

        var user = provider switch
        {
            "github" => "x-access-token",
            "gitlab" => "oauth2",
            "bitbucket" => "x-token-auth",
            _ => "pat",
        };

        var encodedToken = Uri.EscapeDataString(token);

        return $"{uri.Scheme}://{user}:{encodedToken}@{uri.Host}{(uri.IsDefaultPort ? "" : $":{uri.Port}")}{uri.PathAndQuery}";
    }

    private static async Task<(bool Success, string Output)> RunGit(string arguments, string workingDirectory, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = arguments,
            WorkingDirectory = workingDirectory,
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

        var exited = process.WaitForExit(30_000);
        if (!exited)
        {
            process.Kill();
            return (false, "Git command timed out after 30 seconds.");
        }

        return (process.ExitCode == 0, process.ExitCode == 0 ? stdout : stderr);
    }

    public static string SanitizeOutput(string output)
    {
        return System.Text.RegularExpressions.Regex.Replace(
            output,
            @"https?://[^\s]+@",
            "https://***@");
    }

    public static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
        }
        catch
        {
            // Best effort cleanup
        }
    }
}
