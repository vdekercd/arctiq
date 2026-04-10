using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using Arctiq.API.Services.Crypto;
using Arctiq.API.Services.Eval;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Arctiq.API.Tests.Services.Eval;

public class EvalExecutionServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;

    public EvalExecutionServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    private (IServiceScopeFactory ScopeFactory, ArctiqDbContext Db) CreateServices()
    {
        var services = new ServiceCollection();

        services.AddDbContext<ArctiqDbContext>(opt =>
            opt.UseSqlite(_connection));

        var env = Substitute.For<IHostEnvironment>();
        env.EnvironmentName.Returns("Development");
        services.AddSingleton(env);
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ARCTIQ_MASTER_KEY"] = "AABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDD",
            })
            .Build());
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<EncryptionService>();

        // Mock LLM client that returns a fixed response
        var llm = Substitute.For<LlmProviderClient>(
            Substitute.For<IHttpClientFactory>(),
            NullLogger<LlmProviderClient>.Instance);
        llm.CompleteAsync(
            Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>(),
            Arg.Any<string?>())
            .Returns(Task.FromResult(new LlmResponse("YES this is a great response", 0.5, 0.001)));
        services.AddScoped(_ => llm);

        var provider = services.BuildServiceProvider();
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
        var db = provider.GetRequiredService<ArctiqDbContext>();
        db.Database.EnsureCreated();
        return (scopeFactory, db);
    }

    private async Task<(Guid RunId, Guid CaseId)> SeedRunAsync(ArctiqDbContext db)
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
            Name = "eval-skill",
            Slug = "eval-skill",
        };
        var version = new SkillVersion
        {
            Id = Guid.NewGuid(),
            SkillId = skill.Id,
            VersionNumber = 1,
            SkillMdBody = "You are a helpful assistant.",
            Frontmatter = "{}",
        };
        skill.LatestVersionId = version.Id;

        var suite = new EvalSuite
        {
            Id = Guid.NewGuid(),
            SkillId = skill.Id,
            RawJson = "{}",
        };
        var evalCase = new EvalCase
        {
            Id = Guid.NewGuid(),
            SuiteId = suite.Id,
            ExternalId = 1,
            Name = "Test Case",
            Prompt = "Say hello",
            DisplayOrder = 0,
        };
        var assertion = new Assertion
        {
            Id = Guid.NewGuid(),
            CaseId = evalCase.Id,
            ExternalId = "a1",
            Text = "Response is friendly",
            Weight = 1.0,
            DisplayOrder = 0,
        };

        var crypto = new EncryptionService(
            new ConfigurationBuilder()
                .AddInMemoryCollection(new[] { KeyValuePair.Create<string, string?>("ARCTIQ_MASTER_KEY", "AABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDD") })
                .Build());

        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = "openai",
            DisplayName = "Test OpenAI",
            EncryptedApiKey = crypto.Encrypt("sk-test"),
            Status = ProviderStatus.Connected,
        };
        var run = new Run
        {
            Id = Guid.NewGuid(),
            SkillId = skill.Id,
            ProviderId = provider.Id,
            Model = "gpt-4o",
            Status = RunStatus.Running,
        };

        db.Repositories.Add(repo);
        db.Skills.Add(skill);
        db.SkillVersions.Add(version);
        db.EvalSuites.Add(suite);
        db.EvalCases.Add(evalCase);
        db.Assertions.Add(assertion);
        db.Providers.Add(provider);
        db.Runs.Add(run);
        await db.SaveChangesAsync();

        return (run.Id, evalCase.Id);
    }

    [Fact]
    public async Task ExecuteAsync_CompletesRunSuccessfully()
    {
        var (scopeFactory, db) = CreateServices();
        var (runId, _) = await SeedRunAsync(db);

        var service = new EvalExecutionService(scopeFactory, NullLogger<EvalExecutionService>.Instance);
        await service.ExecuteAsync(runId, CancellationToken.None);

        // Re-query from fresh context to avoid stale change tracking
        var run = await db.Runs.AsNoTracking().FirstAsync(r => r.Id == runId);
        Assert.Equal(RunStatus.Completed, run.Status);
    }

    [Fact]
    public async Task ExecuteAsync_CreatesCaseResults()
    {
        var (scopeFactory, db) = CreateServices();
        var (runId, caseId) = await SeedRunAsync(db);

        var service = new EvalExecutionService(scopeFactory, NullLogger<EvalExecutionService>.Instance);
        await service.ExecuteAsync(runId, CancellationToken.None);

        var caseResult = await db.RunCaseResults
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.RunId == runId && r.CaseId == caseId);

        Assert.NotNull(caseResult);
        Assert.Equal(CaseResultStatus.Done, caseResult.Status);
        Assert.NotNull(caseResult.LlmResponse);
        Assert.NotNull(caseResult.Score);
        Assert.True(caseResult.LatencySeconds >= 0);
    }

    [Fact]
    public async Task ExecuteAsync_StoresAssertionResults()
    {
        var (scopeFactory, db) = CreateServices();
        var (runId, caseId) = await SeedRunAsync(db);

        var service = new EvalExecutionService(scopeFactory, NullLogger<EvalExecutionService>.Instance);
        await service.ExecuteAsync(runId, CancellationToken.None);

        var caseResult = await db.RunCaseResults
            .AsNoTracking()
            .FirstAsync(r => r.RunId == runId && r.CaseId == caseId);

        Assert.NotNull(caseResult.AssertionResultsJson);
        Assert.Contains("Response is friendly", caseResult.AssertionResultsJson);
    }

    [Fact]
    public async Task ExecuteAsync_RunNotFound_DoesNotThrow()
    {
        var (scopeFactory, _) = CreateServices();

        var service = new EvalExecutionService(scopeFactory, NullLogger<EvalExecutionService>.Instance);
        await service.ExecuteAsync(Guid.NewGuid(), CancellationToken.None);

        // Should complete without throwing
    }

    [Fact]
    public async Task ExecuteAsync_NoCases_CompletesRunAsCompleted()
    {
        var (scopeFactory, db) = CreateServices();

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
            Name = "empty-skill",
            Slug = "empty-skill",
        };
        // No eval suite = no cases
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = "openai",
            DisplayName = "Test",
            Status = ProviderStatus.Connected,
        };
        var run = new Run
        {
            Id = Guid.NewGuid(),
            SkillId = skill.Id,
            ProviderId = provider.Id,
            Model = "gpt-4o",
            Status = RunStatus.Running,
        };
        db.Repositories.Add(repo);
        db.Skills.Add(skill);
        db.Providers.Add(provider);
        db.Runs.Add(run);
        await db.SaveChangesAsync();

        var service = new EvalExecutionService(scopeFactory, NullLogger<EvalExecutionService>.Instance);
        await service.ExecuteAsync(run.Id, CancellationToken.None);

        // Re-query to avoid stale change tracking
        var result = await db.Runs.AsNoTracking().FirstAsync(r => r.Id == run.Id);
        Assert.Equal(RunStatus.Completed, result.Status);
    }

    [Fact]
    public async Task ExecuteAsync_ScoresAssertionsCorrectly()
    {
        var (scopeFactory, db) = CreateServices();
        var (runId, caseId) = await SeedRunAsync(db);

        var service = new EvalExecutionService(scopeFactory, NullLogger<EvalExecutionService>.Instance);
        await service.ExecuteAsync(runId, CancellationToken.None);

        var caseResult = await db.RunCaseResults
            .AsNoTracking()
            .FirstAsync(r => r.RunId == runId && r.CaseId == caseId);

        // The mock LLM returns "YES" for judge calls, so all assertions pass → 100% score
        Assert.Equal(100.0, caseResult.Score);
    }
}
