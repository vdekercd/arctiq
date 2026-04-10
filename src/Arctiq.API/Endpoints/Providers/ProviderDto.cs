namespace Arctiq.API.Endpoints.Providers;

public record ProviderDto
{
    public Guid Id { get; init; }
    public required string ProviderType { get; init; }
    public required string DisplayName { get; init; }
    public string? MaskedApiKey { get; init; }
    public string? BaseUrl { get; init; }
    public required string Status { get; init; }
    public string? StatusMessage { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
