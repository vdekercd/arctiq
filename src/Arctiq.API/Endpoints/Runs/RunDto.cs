namespace Arctiq.API.Endpoints.Runs;

public record RunDto
{
    public Guid Id { get; init; }
    public Guid SkillId { get; init; }
    public required string SkillName { get; init; }
    public int? SkillVersion { get; init; }
    public Guid ProviderId { get; init; }
    public required string ProviderName { get; init; }
    public required string Model { get; init; }
    public required string Status { get; init; }
    public double? Score { get; init; }
    public double? TotalCostDollars { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}

public record RunDetailDto : RunDto
{
    public List<RunCaseDto> Cases { get; init; } = [];
    public string? SkillContent { get; init; }
}

public record AssertionResultDto(string Text, bool Passed);

public record RunCaseDto
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public int DisplayOrder { get; init; }
    public string CaseStatus { get; init; } = "pending";
    public double? Score { get; init; }
    public double? LatencySeconds { get; init; }
    public double? CostDollars { get; init; }
    public List<AssertionResultDto> Assertions { get; init; } = [];
    public string? Prompt { get; init; }
    public string? LlmResponse { get; init; }
    public string? Files { get; init; }
    public string? ErrorMessage { get; init; }
}
