using System.Reflection;
using FastEndpoints;

namespace Arctiq.API.Endpoints.Health;

public class HealthReadyEndpoint : EndpointWithoutRequest<HealthReadyResponse>
{
    private static readonly string AppVersion =
        Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString()
        ?? "0.0.0";

    public override void Configure()
    {
        Get("/api/health/ready");
        AllowAnonymous();
        Options(x => x.WithTags("Health"));
    }

    public override Task HandleAsync(CancellationToken ct)
        => SendAsync(new HealthReadyResponse
        {
            Status = "ok",
            Version = AppVersion,
            Timestamp = DateTime.UtcNow
        }, cancellation: ct);
}

public record HealthReadyResponse
{
    public required string Status { get; init; }
    public required string Version { get; init; }
    public DateTime Timestamp { get; init; }
}
