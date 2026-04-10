namespace Arctiq.API.Data.Entities;

public class Repository : ITimestamped
{
    public Guid Id { get; set; }

    /// <summary>"github" | "gitlab" | "bitbucket" | "azure_devops"</summary>
    public required string Provider { get; set; }

    /// <summary>e.g. "acme-corp / customer-support-agent"</summary>
    public required string DisplayName { get; set; }

    /// <summary>Full repository URL</summary>
    public required string Url { get; set; }

    /// <summary>Required for Azure DevOps</summary>
    public string? Organization { get; set; }

    public string DefaultBranch { get; set; } = "main";

    /// <summary>Relative path to skills directory, e.g. "/skills"</summary>
    public string? SkillsPath { get; set; }

    /// <summary>AES-256-GCM encrypted PAT / token — never exposed via API</summary>
    public byte[]? EncryptedToken { get; set; }

    public string Status { get; set; } = RepositoryStatus.Pending;

    public string? Description { get; set; }

    public bool IsPrivate { get; set; }

    public int? Stars { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
