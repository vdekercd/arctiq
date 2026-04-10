namespace Arctiq.API.Data.Entities;

public class RunCaseResult : ITimestamped
{
    public Guid Id { get; set; }
    public Guid RunId { get; set; }
    public Run Run { get; set; } = null!;
    public Guid CaseId { get; set; }
    public EvalCase Case { get; set; } = null!;
    public string Status { get; set; } = CaseResultStatus.Pending;
    public string? LlmResponse { get; set; }
    public double? Score { get; set; }              // 0.0 – 1.0
    public double? LatencySeconds { get; set; }
    public double? CostDollars { get; set; }
    public string? ErrorMessage { get; set; }
    public string? AssertionResultsJson { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
