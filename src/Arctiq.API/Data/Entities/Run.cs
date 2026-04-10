namespace Arctiq.API.Data.Entities;

public class Run : ITimestamped
{
    public Guid Id { get; set; }
    public Guid SkillId { get; set; }
    public Skill Skill { get; set; } = null!;
    public Guid ProviderId { get; set; }
    public Provider Provider { get; set; } = null!;
    public required string Model { get; set; }
    public string Status { get; set; } = RunStatus.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
