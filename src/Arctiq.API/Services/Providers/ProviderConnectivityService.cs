using Arctiq.API.Data.Entities;

namespace Arctiq.API.Services.Providers;

public record ConnectivityResult(string Status, string? Message);

public class ProviderConnectivityService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly ILogger<ProviderConnectivityService> _logger;

    public ProviderConnectivityService(IHttpClientFactory httpFactory, ILogger<ProviderConnectivityService> logger)
    {
        _httpFactory = httpFactory;
        _logger = logger;
    }

    public async Task<ConnectivityResult> CheckAsync(string providerType, string? apiKey, string? baseUrl, CancellationToken ct = default)
    {
        try
        {
            var (success, message) = providerType switch
            {
                "ollama"     => await CheckLocalAsync(baseUrl, ct),
                "anthropic"  => await CheckAnthropicAsync(apiKey, ct),
                "openai"     => await CheckOpenAiAsync(apiKey, ct),
                "azure"      => await CheckAzureOpenAiAsync(apiKey, baseUrl, ct),
                "aifoundry"  => await CheckAiFoundryAsync(apiKey, baseUrl, ct),
                _            => (false, "Unknown provider type."),
            };

            return new ConnectivityResult(success ? ProviderStatus.Connected : ProviderStatus.Error, success ? null : message);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Connectivity check failed for provider type {ProviderType}", providerType);
            return new ConnectivityResult(ProviderStatus.Error, ex.Message);
        }
    }

    private async Task<(bool, string?)> CheckLocalAsync(string? baseUrl, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(baseUrl)) return (false, "Base URL is required.");

        var client = _httpFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(5);

        var ollamaUrl   = baseUrl.TrimEnd('/') + "/api/tags";
        var lmStudioUrl = baseUrl.TrimEnd('/') + "/v1/models";

        try
        {
            var res = await client.GetAsync(ollamaUrl, ct);
            if (res.IsSuccessStatusCode) return (true, null);
        }
        catch { /* try LM Studio fallback */ }

        try
        {
            var res = await client.GetAsync(lmStudioUrl, ct);
            if (res.IsSuccessStatusCode) return (true, null);
            return (false, $"Could not reach local endpoint. Last attempt returned HTTP {(int)res.StatusCode} {res.ReasonPhrase}.");
        }
        catch (Exception ex) { return (false, $"Could not reach local endpoint: {ex.Message}"); }
    }

    private async Task<(bool, string?)> CheckAnthropicAsync(string? apiKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) return (false, "API key is required.");

        var client = _httpFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(10);
        client.DefaultRequestHeaders.Add("x-api-key", apiKey);
        client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        var res = await client.GetAsync("https://api.anthropic.com/v1/models", ct);
        return res.IsSuccessStatusCode
            ? (true, null)
            : (false, $"HTTP {(int)res.StatusCode} {res.ReasonPhrase}.");
    }

    private async Task<(bool, string?)> CheckOpenAiAsync(string? apiKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) return (false, "API key is required.");

        var client = _httpFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(10);
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var res = await client.GetAsync("https://api.openai.com/v1/models", ct);
        return res.IsSuccessStatusCode
            ? (true, null)
            : (false, $"HTTP {(int)res.StatusCode} {res.ReasonPhrase}.");
    }

    private async Task<(bool, string?)> CheckAiFoundryAsync(string? apiKey, string? baseUrl, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) return (false, "API key is required.");
        if (string.IsNullOrWhiteSpace(baseUrl)) return (false, "Base URL is required.");

        var client = _httpFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(10);
        client.DefaultRequestHeaders.Add("api-key", apiKey);

        var url = baseUrl.TrimEnd('/') + "/models?api-version=2024-12-01-preview";
        var res = await client.GetAsync(url, ct);
        return res.IsSuccessStatusCode
            ? (true, null)
            : (false, $"HTTP {(int)res.StatusCode} {res.ReasonPhrase}.");
    }

    private async Task<(bool, string?)> CheckAzureOpenAiAsync(string? apiKey, string? baseUrl, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) return (false, "API key is required.");
        if (string.IsNullOrWhiteSpace(baseUrl)) return (false, "Base URL is required.");

        var client = _httpFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(10);
        client.DefaultRequestHeaders.Add("api-key", apiKey);

        var url = baseUrl.TrimEnd('/') + "/openai/models?api-version=2024-02-01";
        var res = await client.GetAsync(url, ct);
        return res.IsSuccessStatusCode
            ? (true, null)
            : (false, $"HTTP {(int)res.StatusCode} {res.ReasonPhrase}.");
    }
}
