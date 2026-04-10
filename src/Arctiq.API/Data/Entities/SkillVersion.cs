namespace Arctiq.API.Data.Entities;

public class SkillVersion
{
    public Guid Id { get; set; }
    public Guid SkillId { get; set; }
    public int VersionNumber { get; set; }
    public required string SkillMdBody { get; set; }
    public required string Frontmatter { get; set; }
    public string? SourceType { get; set; }
    public string? SourceRef { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Skill Skill { get; set; } = null!;
}
