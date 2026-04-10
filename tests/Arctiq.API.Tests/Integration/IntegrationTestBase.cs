using System.Net.Http.Json;
using System.Text.Json;
using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using Arctiq.API.Services.Crypto;
using Microsoft.Extensions.DependencyInjection;

namespace Arctiq.API.Tests.Integration;

public abstract class IntegrationTestBase : IClassFixture<ApiFixture>
{
    protected readonly HttpClient Client;
    protected readonly ApiFixture Factory;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    protected IntegrationTestBase(ApiFixture factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    protected async Task<T?> GetAsync<T>(string url) where T : class
    {
        var res = await Client.GetAsync(url);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<T>(JsonOptions);
    }

    protected async Task<(System.Net.HttpStatusCode Status, T? Body)> PostAsync<T>(string url, object? body = null)
        where T : class
    {
        var res = await Client.PostAsJsonAsync(url, body);
        T? result = null;
        if (res.IsSuccessStatusCode)
            result = await res.Content.ReadFromJsonAsync<T>(JsonOptions);
        return (res.StatusCode, result);
    }

    protected async Task<(System.Net.HttpStatusCode Status, T? Body)> PutAsync<T>(string url, object body)
        where T : class
    {
        var res = await Client.PutAsJsonAsync(url, body);
        T? result = null;
        if (res.IsSuccessStatusCode)
            result = await res.Content.ReadFromJsonAsync<T>(JsonOptions);
        return (res.StatusCode, result);
    }

    protected async Task<System.Net.HttpStatusCode> DeleteAsync(string url)
    {
        var res = await Client.DeleteAsync(url);
        return res.StatusCode;
    }

    protected void RunInScope(Action<ArctiqDbContext> action)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArctiqDbContext>();
        action(db);
    }

    protected async Task RunInScopeAsync(Func<ArctiqDbContext, Task> action)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArctiqDbContext>();
        await action(db);
    }

    protected async Task<Provider> SeedProviderAsync(string type = "openai", string name = "Test Provider")
    {
        Provider provider = null!;
        await RunInScopeAsync(async db =>
        {
            using var scope = Factory.Services.CreateScope();
            var crypto = scope.ServiceProvider.GetRequiredService<EncryptionService>();
            provider = new Provider
            {
                Id = Guid.NewGuid(),
                ProviderType = type,
                DisplayName = name,
                EncryptedApiKey = crypto.Encrypt("sk-test-key-123456789"),
                Status = ProviderStatus.Connected,
            };
            db.Providers.Add(provider);
            await db.SaveChangesAsync();
        });
        return provider;
    }

    protected async Task<Repository> SeedRepositoryAsync(string provider = "github", string name = "Test Repo")
    {
        Repository repo = null!;
        await RunInScopeAsync(async db =>
        {
            repo = new Repository
            {
                Id = Guid.NewGuid(),
                Provider = provider,
                DisplayName = name,
                Url = $"https://github.com/org/{Guid.NewGuid()}",
                Status = RepositoryStatus.Connected,
            };
            db.Repositories.Add(repo);
            await db.SaveChangesAsync();
        });
        return repo;
    }

    protected async Task<(Skill Skill, Repository Repo)> SeedSkillAsync(string name = "test-skill")
    {
        var repo = await SeedRepositoryAsync();
        Skill skill = null!;
        await RunInScopeAsync(async db =>
        {
            skill = new Skill
            {
                Id = Guid.NewGuid(),
                RepositoryId = repo.Id,
                Name = name,
                Slug = name.ToLowerInvariant().Replace(' ', '-'),
            };
            db.Skills.Add(skill);

            var version = new SkillVersion
            {
                Id = Guid.NewGuid(),
                SkillId = skill.Id,
                VersionNumber = 1,
                SkillMdBody = "You are a helpful assistant.",
                Frontmatter = "{}",
            };
            db.SkillVersions.Add(version);
            skill.LatestVersionId = version.Id;

            var suite = new EvalSuite
            {
                Id = Guid.NewGuid(),
                SkillId = skill.Id,
                RawJson = "{}",
            };
            db.EvalSuites.Add(suite);

            var evalCase = new EvalCase
            {
                Id = Guid.NewGuid(),
                SuiteId = suite.Id,
                ExternalId = 1,
                Name = "Test Case",
                Prompt = "Hello",
                DisplayOrder = 0,
            };
            db.EvalCases.Add(evalCase);

            var assertion = new Assertion
            {
                Id = Guid.NewGuid(),
                CaseId = evalCase.Id,
                ExternalId = "a1",
                Text = "Response is friendly",
                Weight = 1.0,
                DisplayOrder = 0,
            };
            db.Assertions.Add(assertion);

            await db.SaveChangesAsync();
        });
        return (skill, repo);
    }

    protected async Task<(Run Run, Skill Skill, Provider Provider)> SeedRunAsync(
        string status = "draft")
    {
        var (skill, _) = await SeedSkillAsync();
        var provider = await SeedProviderAsync();
        Run run = null!;
        await RunInScopeAsync(async db =>
        {
            run = new Run
            {
                Id = Guid.NewGuid(),
                SkillId = skill.Id,
                ProviderId = provider.Id,
                Model = "gpt-4o",
                Status = status,
            };
            db.Runs.Add(run);
            await db.SaveChangesAsync();
        });
        return (run, skill, provider);
    }
}
