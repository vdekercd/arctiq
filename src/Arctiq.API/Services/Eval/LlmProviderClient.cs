using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Arctiq.API.Services.Eval;

public record LlmResponse(string Text, double LatencySeconds, double CostDollars);

public class LlmProviderClient
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly ILogger<LlmProviderClient> _logger;

    private static readonly JsonSerializerOptions _json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public LlmProviderClient(IHttpClientFactory httpFactory, ILogger<LlmProviderClient> logger)
    {
        _httpFactory = httpFactory;
        _logger = logger;
    }

    public virtual Task<LlmResponse> CompleteAsync(
        string providerType, string? apiKey, string? baseUrl, string model,
        string prompt, CancellationToken ct = default, string? systemPrompt = null) =>
        providerType switch
        {
            "anthropic"  => AnthropicAsync(apiKey!, model, prompt, ct, systemPrompt),
            "openai"     => OpenAiAsync(apiKey!, model, prompt, ct, systemPrompt),
            "azure"      => AzureOpenAiAsync(apiKey!, baseUrl!, model, prompt, ct, systemPrompt),
            "aifoundry"  => AiFoundryAsync(apiKey!, baseUrl!, model, prompt, ct, systemPrompt),
            "ollama"     => OllamaAsync(baseUrl!, model, prompt, ct, systemPrompt),
            _            => throw new NotSupportedException($"Provider type '{providerType}' is not supported."),
        };

    // ── Anthropic ─────────────────────────────────────────────

    private async Task<LlmResponse> AnthropicAsync(string apiKey, string model, string prompt, CancellationToken ct, string? systemPrompt = null)
    {
        var client = _httpFactory.CreateClient("llm");
        client.DefaultRequestHeaders.Add("x-api-key", apiKey);
        client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        var body = JsonSerializer.Serialize(new
        {
            model,
            max_tokens = 1024,
            system = systemPrompt,
            messages = new[] { new { role = "user", content = prompt } },
        }, _json);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var res = await client.PostAsync(
            "https://api.anthropic.com/v1/messages",
            new StringContent(body, Encoding.UTF8, "application/json"), ct);
        sw.Stop();

        res.EnsureSuccessStatusCode();
        var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var text = json.RootElement.GetProperty("content")[0].GetProperty("text").GetString() ?? "";

        var inputTokens  = json.RootElement.GetProperty("usage").GetProperty("input_tokens").GetInt32();
        var outputTokens = json.RootElement.GetProperty("usage").GetProperty("output_tokens").GetInt32();
        var cost = EstimateCost("anthropic", model, inputTokens, outputTokens);

        return new LlmResponse(text, sw.Elapsed.TotalSeconds, cost);
    }

    // ── OpenAI ────────────────────────────────────────────────

    private async Task<LlmResponse> OpenAiAsync(string apiKey, string model, string prompt, CancellationToken ct, string? systemPrompt = null)
    {
        var client = _httpFactory.CreateClient("llm");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var messages = systemPrompt is not null
            ? new[] { new { role = "system", content = systemPrompt }, new { role = "user", content = prompt } }
            : new[] { new { role = "user", content = prompt } };

        var body = JsonSerializer.Serialize(new { model, messages }, _json);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var res = await client.PostAsync(
            "https://api.openai.com/v1/chat/completions",
            new StringContent(body, Encoding.UTF8, "application/json"), ct);
        sw.Stop();

        res.EnsureSuccessStatusCode();
        var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var text = json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";

        var inputTokens  = json.RootElement.GetProperty("usage").GetProperty("prompt_tokens").GetInt32();
        var outputTokens = json.RootElement.GetProperty("usage").GetProperty("completion_tokens").GetInt32();
        var cost = EstimateCost("openai", model, inputTokens, outputTokens);

        return new LlmResponse(text, sw.Elapsed.TotalSeconds, cost);
    }

    // ── Azure OpenAI ──────────────────────────────────────────

    private async Task<LlmResponse> AzureOpenAiAsync(string apiKey, string baseUrl, string model, string prompt, CancellationToken ct, string? systemPrompt = null)
    {
        var client = _httpFactory.CreateClient("llm");
        client.DefaultRequestHeaders.Add("api-key", apiKey);

        var messages = systemPrompt is not null
            ? new[] { new { role = "system", content = systemPrompt }, new { role = "user", content = prompt } }
            : new[] { new { role = "user", content = prompt } };

        var body = JsonSerializer.Serialize(new { messages }, _json);

        var url = $"{baseUrl.TrimEnd('/')}/openai/deployments/{model}/chat/completions?api-version=2024-02-01";

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var res = await client.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/json"), ct);
        sw.Stop();

        res.EnsureSuccessStatusCode();
        var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var text = json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";

        return new LlmResponse(text, sw.Elapsed.TotalSeconds, 0);
    }

    // ── Azure AI Foundry ──────────────────────────────────────

    private async Task<LlmResponse> AiFoundryAsync(string apiKey, string baseUrl, string model, string prompt, CancellationToken ct, string? systemPrompt = null)
    {
        var client = _httpFactory.CreateClient("llm");
        client.DefaultRequestHeaders.Add("api-key", apiKey);

        var messages = systemPrompt is not null
            ? new[] { new { role = "system", content = systemPrompt }, new { role = "user", content = prompt } }
            : new[] { new { role = "user", content = prompt } };

        var body = JsonSerializer.Serialize(new { model, messages }, _json);

        var url = $"{baseUrl.TrimEnd('/')}/models/chat/completions?api-version=2024-12-01-preview";

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var res = await client.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/json"), ct);
        sw.Stop();

        res.EnsureSuccessStatusCode();
        var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var text = json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";

        return new LlmResponse(text, sw.Elapsed.TotalSeconds, 0);
    }

    // ── Google AI ─────────────────────────────────────────────

    private async Task<LlmResponse> GoogleAiAsync(string apiKey, string model, string prompt, CancellationToken ct, string? systemPrompt = null)
    {
        var client = _httpFactory.CreateClient("llm");

        var body = systemPrompt is not null
            ? JsonSerializer.Serialize(new
            {
                systemInstruction = new { parts = new[] { new { text = systemPrompt } } },
                contents = new[] { new { parts = new[] { new { text = prompt } } } },
            }, _json)
            : JsonSerializer.Serialize(new
            {
                contents = new[] { new { parts = new[] { new { text = prompt } } } },
            }, _json);

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={Uri.EscapeDataString(apiKey)}";

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var res = await client.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/json"), ct);
        sw.Stop();

        res.EnsureSuccessStatusCode();
        var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var text = json.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text").GetString() ?? "";

        return new LlmResponse(text, sw.Elapsed.TotalSeconds, 0);
    }

    // ── Ollama / Local ────────────────────────────────────────

    private async Task<LlmResponse> OllamaAsync(string baseUrl, string model, string prompt, CancellationToken ct, string? systemPrompt = null)
    {
        var client = _httpFactory.CreateClient("llm");

        var messages = systemPrompt is not null
            ? new[] { new { role = "system", content = systemPrompt }, new { role = "user", content = prompt } }
            : new[] { new { role = "user", content = prompt } };

        var body = JsonSerializer.Serialize(new { model, messages, stream = false }, _json);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var res = await client.PostAsync(
            $"{baseUrl.TrimEnd('/')}/api/chat",
            new StringContent(body, Encoding.UTF8, "application/json"), ct);
        sw.Stop();

        res.EnsureSuccessStatusCode();
        var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var text = json.RootElement.GetProperty("message").GetProperty("content").GetString() ?? "";

        return new LlmResponse(text, sw.Elapsed.TotalSeconds, 0);
    }

    // ── Cost estimation ───────────────────────────────────────

    private static double EstimateCost(string provider, string model, int inputTokens, int outputTokens)
    {
        // Prices per 1M tokens (input / output) in USD — approximate as of mid-2025
        var (inputPer1M, outputPer1M) = (provider, model) switch
        {
            ("anthropic", var m) when m.Contains("opus")   => (15.0, 75.0),
            ("anthropic", var m) when m.Contains("sonnet") => (3.0,  15.0),
            ("anthropic", _)                                => (0.25,  1.25),
            ("openai",    var m) when m.Contains("gpt-4o") => (5.0,  15.0),
            ("openai",    var m) when m.Contains("o3")     => (10.0, 40.0),
            ("openai",    _)                                => (0.15,  0.60),
            _ => (0.0, 0.0),
        };
        return (inputTokens * inputPer1M + outputTokens * outputPer1M) / 1_000_000.0;
    }
}
