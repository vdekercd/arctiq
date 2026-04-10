namespace Arctiq.API.Data.Entities;

public class EvalCase
{
    public Guid Id { get; set; }
    public Guid SuiteId { get; set; }
    public int ExternalId { get; set; }
    public string? Name { get; set; }
    public required string Prompt { get; set; }
    public string? ExpectedOutput { get; set; }
    public string? Files { get; set; }
    public int DisplayOrder { get; set; }

    public EvalSuite Suite { get; set; } = null!;
    public ICollection<Assertion> Assertions { get; set; } = [];
}
