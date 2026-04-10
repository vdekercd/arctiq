namespace Arctiq.API.Data.Entities;

public class EvalSuite
{
    public Guid Id { get; set; }
    public Guid SkillId { get; set; }
    public required string RawJson { get; set; }
    public DateTime ImportedAt { get; set; } = DateTime.UtcNow;

    public Skill Skill { get; set; } = null!;
    public ICollection<EvalCase> Cases { get; set; } = [];
}
