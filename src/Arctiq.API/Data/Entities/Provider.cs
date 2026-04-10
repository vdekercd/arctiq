namespace Arctiq.API.Data.Entities;

public class Provider : ITimestamped
{
    public Guid Id { get; set; }
    public required string ProviderType { get; set; }
    public required string DisplayName { get; set; }
    public byte[]? EncryptedApiKey { get; set; }
    public string? BaseUrl { get; set; }
    public string Status { get; set; } = ProviderStatus.Pending;
    public string? StatusMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
