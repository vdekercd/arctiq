namespace Arctiq.API.Data.Entities;

public class Skill : ITimestamped
{
    public Guid Id { get; set; }
    public Guid RepositoryId { get; set; }
    public required string Name { get; set; }
    public required string Slug { get; set; }
    public string? Description { get; set; }
    public Guid? LatestVersionId { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Repository Repository { get; set; } = null!;
    public ICollection<SkillVersion> Versions { get; set; } = [];
    public EvalSuite? EvalSuite { get; set; }
}
