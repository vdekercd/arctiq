using System.Net;
using Arctiq.API.Data.Entities;
using Arctiq.API.Services.Providers;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Arctiq.API.Tests.Services.Providers;

public class ProviderConnectivityServiceTests
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly ProviderConnectivityService _service;

    public ProviderConnectivityServiceTests()
    {
        _httpFactory = Substitute.For<IHttpClientFactory>();
        _service = new ProviderConnectivityService(
            _httpFactory,
            NullLogger<ProviderConnectivityService>.Instance);
    }

    private void SetupHttpClient(HttpStatusCode statusCode, string name = "default")
    {
        var handler = new FakeHandler(statusCode);
        var client = new HttpClient(handler);
        _httpFactory.CreateClient(Arg.Any<string>()).Returns(client);
    }

    // ── OpenAI ──────────────────────────────────────────────

    [Fact]
    public async Task CheckAsync_OpenAI_WithSuccessfulResponse_ReturnsConnected()
    {
        SetupHttpClient(HttpStatusCode.OK);

        var result = await _service.CheckAsync("openai", "sk-test-key", null, CancellationToken.None);

        Assert.Equal(ProviderStatus.Connected, result.Status);
    }

    [Fact]
    public async Task CheckAsync_OpenAI_WithFailedResponse_ReturnsError()
    {
        SetupHttpClient(HttpStatusCode.Unauthorized);

        var result = await _service.CheckAsync("openai", "bad-key", null, CancellationToken.None);

        Assert.Equal(ProviderStatus.Error, result.Status);
    }

    // ── Anthropic ───────────────────────────────────────────

    [Fact]
    public async Task CheckAsync_Anthropic_WithSuccessfulResponse_ReturnsConnected()
    {
        SetupHttpClient(HttpStatusCode.OK);

        var result = await _service.CheckAsync("anthropic", "sk-ant-test", null, CancellationToken.None);

        Assert.Equal(ProviderStatus.Connected, result.Status);
    }

    [Fact]
    public async Task CheckAsync_Anthropic_WithFailedResponse_ReturnsError()
    {
        SetupHttpClient(HttpStatusCode.Forbidden);

        var result = await _service.CheckAsync("anthropic", "bad-key", null, CancellationToken.None);

        Assert.Equal(ProviderStatus.Error, result.Status);
    }

    // ── Ollama ──────────────────────────────────────────────

    [Fact]
    public async Task CheckAsync_Ollama_WithSuccessfulResponse_ReturnsConnected()
    {
        SetupHttpClient(HttpStatusCode.OK);

        var result = await _service.CheckAsync("ollama", null, "http://localhost:11434", CancellationToken.None);

        Assert.Equal(ProviderStatus.Connected, result.Status);
    }

    [Fact]
    public async Task CheckAsync_Ollama_WithFailedResponse_ReturnsError()
    {
        SetupHttpClient(HttpStatusCode.InternalServerError);

        var result = await _service.CheckAsync("ollama", null, "http://localhost:11434", CancellationToken.None);

        Assert.Equal(ProviderStatus.Error, result.Status);
    }

    // ── Azure ───────────────────────────────────────────────

    [Fact]
    public async Task CheckAsync_Azure_WithSuccessfulResponse_ReturnsConnected()
    {
        SetupHttpClient(HttpStatusCode.OK);

        var result = await _service.CheckAsync(
            "azure", "azure-key", "https://myinstance.openai.azure.com", CancellationToken.None);

        Assert.Equal(ProviderStatus.Connected, result.Status);
    }

    [Fact]
    public async Task CheckAsync_Azure_WithFailedResponse_ReturnsError()
    {
        SetupHttpClient(HttpStatusCode.Unauthorized);

        var result = await _service.CheckAsync(
            "azure", "bad-key", "https://myinstance.openai.azure.com", CancellationToken.None);

        Assert.Equal(ProviderStatus.Error, result.Status);
    }

    // ── Unknown provider ────────────────────────────────────

    [Fact]
    public async Task CheckAsync_UnknownProvider_ReturnsError()
    {
        SetupHttpClient(HttpStatusCode.OK);

        var result = await _service.CheckAsync("unknown", "key", null, CancellationToken.None);

        Assert.Equal(ProviderStatus.Error, result.Status);
    }

    // ── Exception handling ──────────────────────────────────

    [Fact]
    public async Task CheckAsync_HttpException_ReturnsError()
    {
        var handler = new ThrowingHandler();
        var client = new HttpClient(handler);
        _httpFactory.CreateClient(Arg.Any<string>()).Returns(client);

        var result = await _service.CheckAsync("openai", "key", null, CancellationToken.None);

        Assert.Equal(ProviderStatus.Error, result.Status);
    }

    // ── Fake handlers ───────────────────────────────────────

    private class FakeHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        public FakeHandler(HttpStatusCode statusCode) => _statusCode = statusCode;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent("{}"),
            });
    }

    private class ThrowingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("Connection refused");
    }
}
