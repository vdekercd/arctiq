using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Tests.Data;

public class ArctiqDbContextTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ArctiqDbContext _db;

    public ArctiqDbContextTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<ArctiqDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new ArctiqDbContext(options);
        _db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    // ── Timestamp behaviour ─────────────────────────────────

    [Fact]
    public async Task SaveChangesAsync_NewEntity_SetsCreatedAtAndUpdatedAt()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = "openai",
            DisplayName = "Test",
        };

        _db.Providers.Add(provider);
        await _db.SaveChangesAsync();

        Assert.True(provider.CreatedAt >= before);
        Assert.True(provider.UpdatedAt >= before);
        Assert.Equal(provider.CreatedAt, provider.UpdatedAt);
    }

    [Fact]
    public async Task SaveChangesAsync_ModifiedEntity_UpdatesOnlyUpdatedAt()
    {
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = "openai",
            DisplayName = "Test",
        };
        _db.Providers.Add(provider);
        await _db.SaveChangesAsync();

        var createdAt = provider.CreatedAt;
        await Task.Delay(10); // ensure time difference

        provider.DisplayName = "Updated";
        _db.Entry(provider).State = EntityState.Modified;
        await _db.SaveChangesAsync();

        Assert.Equal(createdAt, provider.CreatedAt);
        Assert.True(provider.UpdatedAt > createdAt);
    }

    [Fact]
    public void SaveChanges_Sync_AlsoTouchesTimestamps()
    {
        var repo = new Repository
        {
            Id = Guid.NewGuid(),
            Provider = "github",
            DisplayName = "Test Repo",
            Url = "https://github.com/test/repo",
        };

        _db.Repositories.Add(repo);
        _db.SaveChanges();

        Assert.True(repo.CreatedAt > DateTime.MinValue);
        Assert.Equal(repo.CreatedAt, repo.UpdatedAt);
    }

    [Fact]
    public async Task Timestamps_WorkAcrossMultipleEntityTypes()
    {
        var repo = new Repository
        {
            Id = Guid.NewGuid(),
            Provider = "github",
            DisplayName = "Repo",
            Url = "https://github.com/test/multi",
        };
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = "anthropic",
            DisplayName = "Claude",
        };

        _db.Repositories.Add(repo);
        _db.Providers.Add(provider);
        await _db.SaveChangesAsync();

        Assert.True(repo.CreatedAt > DateTime.MinValue);
        Assert.True(provider.CreatedAt > DateTime.MinValue);
    }

    // ── Relationship tests ──────────────────────────────────

    [Fact]
    public async Task Run_RequiresSkillAndProvider()
    {
        var repo = new Repository
        {
            Id = Guid.NewGuid(),
            Provider = "github",
            DisplayName = "Repo",
            Url = "https://github.com/test/rel",
        };
        var skill = new Skill
        {
            Id = Guid.NewGuid(),
            RepositoryId = repo.Id,
            Repository = repo,
            Name = "test-skill",
            Slug = "test-skill",
        };
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = "openai",
            DisplayName = "OpenAI",
        };
        var run = new Run
        {
            Id = Guid.NewGuid(),
            SkillId = skill.Id,
            Skill = skill,
            ProviderId = provider.Id,
            Provider = provider,
            Model = "gpt-4o",
        };

        _db.Repositories.Add(repo);
        _db.Skills.Add(skill);
        _db.Providers.Add(provider);
        _db.Runs.Add(run);
        await _db.SaveChangesAsync();

        var loaded = await _db.Runs
            .Include(r => r.Skill)
            .Include(r => r.Provider)
            .FirstAsync(r => r.Id == run.Id);

        Assert.Equal("test-skill", loaded.Skill.Name);
        Assert.Equal("OpenAI", loaded.Provider.DisplayName);
    }

    [Fact]
    public async Task RunCaseResult_UniqueConstraint_OnRunIdAndCaseId()
    {
        var (run, evalCase) = await SeedRunWithCaseAsync();

        _db.RunCaseResults.Add(new RunCaseResult
        {
            Id = Guid.NewGuid(),
            RunId = run.Id,
            CaseId = evalCase.Id,
        });
        await _db.SaveChangesAsync();

        // SQLite enforces the unique constraint — adding a duplicate should throw
        _db.RunCaseResults.Add(new RunCaseResult
        {
            Id = Guid.NewGuid(),
            RunId = run.Id,
            CaseId = evalCase.Id,
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    [Fact]
    public async Task Skill_HasVersionsCollection()
    {
        var repo = new Repository
        {
            Id = Guid.NewGuid(),
            Provider = "github",
            DisplayName = "Repo",
            Url = "https://github.com/test/versions",
        };
        var skill = new Skill
        {
            Id = Guid.NewGuid(),
            RepositoryId = repo.Id,
            Repository = repo,
            Name = "versioned-skill",
            Slug = "versioned-skill",
        };

        _db.Repositories.Add(repo);
        _db.Skills.Add(skill);
        _db.SkillVersions.Add(new SkillVersion
        {
            Id = Guid.NewGuid(),
            SkillId = skill.Id,
            Skill = skill,
            VersionNumber = 1,
            SkillMdBody = "v1 body",
            Frontmatter = "{}",
        });
        _db.SkillVersions.Add(new SkillVersion
        {
            Id = Guid.NewGuid(),
            SkillId = skill.Id,
            Skill = skill,
            VersionNumber = 2,
            SkillMdBody = "v2 body",
            Frontmatter = "{}",
        });
        await _db.SaveChangesAsync();

        var loaded = await _db.Skills
            .Include(s => s.Versions)
            .FirstAsync(s => s.Id == skill.Id);

        Assert.Equal(2, loaded.Versions.Count);
    }

    // ── Default status values ───────────────────────────────

    [Fact]
    public void Provider_DefaultStatus_IsPending()
    {
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = "openai",
            DisplayName = "Test",
        };

        Assert.Equal(ProviderStatus.Pending, provider.Status);
    }

    [Fact]
    public void Run_DefaultStatus_IsDraft()
    {
        var run = new Run
        {
            Id = Guid.NewGuid(),
            Model = "gpt-4o",
        };

        Assert.Equal(RunStatus.Draft, run.Status);
    }

    [Fact]
    public void RunCaseResult_DefaultStatus_IsPending()
    {
        var result = new RunCaseResult { Id = Guid.NewGuid() };

        Assert.Equal(CaseResultStatus.Pending, result.Status);
    }

    [Fact]
    public void Repository_DefaultStatus_IsPending()
    {
        var repo = new Repository
        {
            Id = Guid.NewGuid(),
            Provider = "github",
            DisplayName = "Test",
            Url = "https://github.com/test",
        };

        Assert.Equal(RepositoryStatus.Pending, repo.Status);
    }

    [Fact]
    public void Repository_DefaultBranch_IsMain()
    {
        var repo = new Repository
        {
            Id = Guid.NewGuid(),
            Provider = "github",
            DisplayName = "Test",
            Url = "https://github.com/test",
        };

        Assert.Equal("main", repo.DefaultBranch);
    }

    // ── Helpers ──────────────────────────────────────────────

    private async Task<(Run run, EvalCase evalCase)> SeedRunWithCaseAsync()
    {
        var repo = new Repository
        {
            Id = Guid.NewGuid(),
            Provider = "github",
            DisplayName = "Repo",
            Url = $"https://github.com/test/{Guid.NewGuid()}",
        };
        var skill = new Skill
        {
            Id = Guid.NewGuid(),
            RepositoryId = repo.Id,
            Repository = repo,
            Name = "skill",
            Slug = "skill",
        };
        var suite = new EvalSuite
        {
            Id = Guid.NewGuid(),
            SkillId = skill.Id,
            Skill = skill,
            RawJson = "{}",
        };
        var evalCase = new EvalCase
        {
            Id = Guid.NewGuid(),
            SuiteId = suite.Id,
            Suite = suite,
            ExternalId = 1,
            Prompt = "test prompt",
            DisplayOrder = 0,
        };
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = "openai",
            DisplayName = "Test",
        };
        var run = new Run
        {
            Id = Guid.NewGuid(),
            SkillId = skill.Id,
            Skill = skill,
            ProviderId = provider.Id,
            Provider = provider,
            Model = "gpt-4o",
        };

        _db.Repositories.Add(repo);
        _db.Skills.Add(skill);
        _db.EvalSuites.Add(suite);
        _db.EvalCases.Add(evalCase);
        _db.Providers.Add(provider);
        _db.Runs.Add(run);
        await _db.SaveChangesAsync();

        return (run, evalCase);
    }
}
