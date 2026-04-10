using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using Arctiq.API.Services.Crypto;
using Arctiq.API.Services.Git;
using Arctiq.API.Services.Parsing;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Services.Scanning;

public record ScanResult(int SkillsFound, int SkillsImported, int SkillsUpdated, List<string> Errors);

public class RepositoryScanService
{
    private readonly ArctiqDbContext _db;
    private readonly GitProviderService _git;
    private readonly SkillParserService _parser;
    private readonly EncryptionService _crypto;
    private readonly ILogger<RepositoryScanService> _logger;

    public RepositoryScanService(ArctiqDbContext db, GitProviderService git, SkillParserService parser, EncryptionService crypto, ILogger<RepositoryScanService> logger)
    {
        _db = db;
        _git = git;
        _parser = parser;
        _crypto = crypto;
        _logger = logger;
    }

    public async Task<ScanResult> ScanAsync(Guid repositoryId, CancellationToken ct)
    {
        var repo = await _db.Repositories.FirstOrDefaultAsync(r => r.Id == repositoryId, ct)
            ?? throw new KeyNotFoundException($"Repository {repositoryId} not found.");

        if (repo.EncryptedToken is null)
            throw new InvalidOperationException("Repository has no token configured.");

        var token = _crypto.Decrypt(repo.EncryptedToken);
        var basePath = repo.SkillsPath?.Trim('/') ?? "";

        // Clone the repository once
        using var clone = await _git.CloneRepositoryAsync(repo, token, ct);
        if (clone is null)
            return new ScanResult(0, 0, 0, ["Failed to clone repository."]);

        _logger.LogInformation("Scanning repository {RepoName} at path '{BasePath}'", repo.DisplayName, basePath);

        var entries = _git.ListDirectoryInClone(clone, basePath);
        var directories = entries.Where(e => e.IsDirectory).ToList();

        _logger.LogInformation("Found {DirCount} directories at '{BasePath}'", directories.Count, basePath);

        int found = 0, imported = 0, updated = 0;
        var errors = new List<string>();

        // Load existing skills for this repo
        var existingSkills = await _db.Skills
            .Include(s => s.Versions)
            .Include(s => s.EvalSuite).ThenInclude(es => es!.Cases).ThenInclude(c => c.Assertions)
            .Where(s => s.RepositoryId == repositoryId && !s.IsDeleted)
            .ToListAsync(ct);

        foreach (var dir in directories)
        {
            var skillMdPath = $"{dir.Path}/SKILL.md";
            var skillMdContent = await _git.FetchFileFromClone(clone, skillMdPath, ct);

            if (skillMdContent is null)
                continue;

            found++;
            _logger.LogInformation("Found SKILL.md in {Dir}", dir.Name);

            try
            {
                var parsed = _parser.ParseSkillMd(skillMdContent);
                var existingSkill = existingSkills.FirstOrDefault(s => s.Slug == parsed.Slug);

                if (existingSkill is not null)
                {
                    // Update existing skill
                    existingSkill.Name = parsed.Name;
                    existingSkill.Description = parsed.Description;

                    var nextVersion = existingSkill.Versions.Any()
                        ? existingSkill.Versions.Max(v => v.VersionNumber) + 1
                        : 1;

                    var version = new SkillVersion
                    {
                        Id = Guid.NewGuid(),
                        SkillId = existingSkill.Id,
                        VersionNumber = nextVersion,
                        SkillMdBody = parsed.MarkdownBody,
                        Frontmatter = parsed.Frontmatter,
                        SourceType = "scan",
                    };
                    _db.SkillVersions.Add(version);
                    existingSkill.LatestVersionId = version.Id;

                    // Update eval suite
                    await ImportEvalSuiteAsync(clone, dir.Path, existingSkill, ct);

                    updated++;
                }
                else
                {
                    // Create new skill
                    var skill = new Skill
                    {
                        Id = Guid.NewGuid(),
                        RepositoryId = repositoryId,
                        Name = parsed.Name,
                        Slug = parsed.Slug,
                        Description = parsed.Description,
                    };

                    var version = new SkillVersion
                    {
                        Id = Guid.NewGuid(),
                        SkillId = skill.Id,
                        VersionNumber = 1,
                        SkillMdBody = parsed.MarkdownBody,
                        Frontmatter = parsed.Frontmatter,
                        SourceType = "scan",
                    };

                    skill.LatestVersionId = version.Id;

                    _db.Skills.Add(skill);
                    _db.SkillVersions.Add(version);

                    await ImportEvalSuiteAsync(clone, dir.Path, skill, ct);

                    imported++;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error processing skill in {Dir}", dir.Name);
                errors.Add($"{dir.Name}: {ex.Message}");
            }
        }

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Scan complete: {Found} found, {Imported} imported, {Updated} updated, {Errors} errors",
            found, imported, updated, errors.Count);

        return new ScanResult(found, imported, updated, errors);
    }

    private async Task ImportEvalSuiteAsync(GitCloneHandle clone, string skillDirPath, Skill skill, CancellationToken ct)
    {
        var evalsPath = $"{skillDirPath}/evals/evals.json";
        var evalsContent = await _git.FetchFileFromClone(clone, evalsPath, ct);

        if (evalsContent is null) return;

        var parsed = _parser.ParseEvalsJson(evalsContent);

        // Remove existing suite if present
        if (skill.EvalSuite is not null)
        {
            _db.Assertions.RemoveRange(skill.EvalSuite.Cases.SelectMany(c => c.Assertions));
            _db.EvalCases.RemoveRange(skill.EvalSuite.Cases);
            _db.EvalSuites.Remove(skill.EvalSuite);
        }

        var suite = new EvalSuite
        {
            Id = Guid.NewGuid(),
            SkillId = skill.Id,
            RawJson = parsed.RawJson,
        };
        _db.EvalSuites.Add(suite);

        int caseOrder = 0;
        foreach (var pc in parsed.Cases)
        {
            var evalCase = new EvalCase
            {
                Id = Guid.NewGuid(),
                SuiteId = suite.Id,
                ExternalId = pc.Id,
                Name = pc.Name,
                Prompt = pc.Prompt,
                ExpectedOutput = pc.ExpectedOutput,
                Files = pc.FilesJson,
                DisplayOrder = caseOrder++,
            };
            _db.EvalCases.Add(evalCase);

            int assertionOrder = 0;
            foreach (var pa in pc.Assertions)
            {
                var assertion = new Assertion
                {
                    Id = Guid.NewGuid(),
                    CaseId = evalCase.Id,
                    ExternalId = pa.Id,
                    Text = pa.Text,
                    Weight = pa.Weight,
                    DisplayOrder = assertionOrder++,
                };
                _db.Assertions.Add(assertion);
            }
        }
    }
}
