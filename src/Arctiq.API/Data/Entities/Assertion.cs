namespace Arctiq.API.Data.Entities;

public class Assertion
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public required string ExternalId { get; set; }
    public required string Text { get; set; }
    public double Weight { get; set; } = 1.0;
    public int DisplayOrder { get; set; }

    public EvalCase Case { get; set; } = null!;
}
