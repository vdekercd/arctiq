using Arctiq.API.Data.Entities;
using Arctiq.API.Endpoints.Providers;
using Arctiq.API.Endpoints.Repositories;
using Arctiq.API.Endpoints.Runs;
using Arctiq.API.Services.Crypto;
using Microsoft.Extensions.Configuration;

namespace Arctiq.API.Tests.Endpoints;

public class DtoMappingTests
{
    // ── RunDto mapping ──────────────────────────────────────

    [Fact]
    public void RunDto_ToDto_MapsAllFields()
    {
        var run = CreateRun();

        var dto = ListRunsEndpoint.ToDto(run);

        Assert.Equal(run.Id, dto.Id);
        Assert.Equal(run.SkillId, dto.SkillId);
        Assert.Equal("test-skill", dto.SkillName);
        Assert.Equal(run.ProviderId, dto.ProviderId);
        Assert.Equal("OpenAI", dto.ProviderName);
        Assert.Equal("gpt-4o", dto.Model);
        Assert.Equal(RunStatus.Draft, dto.Status);
    }

    [Fact]
    public void RunDto_ToDto_PreservesTimestamps()
    {
        var run = CreateRun();
        run.CreatedAt = new DateTime(2025, 1, 15, 10, 0, 0, DateTimeKind.Utc);
        run.UpdatedAt = new DateTime(2025, 1, 15, 11, 0, 0, DateTimeKind.Utc);

        var dto = ListRunsEndpoint.ToDto(run);

        Assert.Equal(run.CreatedAt, dto.CreatedAt);
        Assert.Equal(run.UpdatedAt, dto.UpdatedAt);
    }

    // ── ProviderDto mapping ─────────────────────────────────

    [Fact]
    public void ProviderDto_ToDto_MasksApiKey()
    {
        var crypto = CreateCrypto();
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = "openai",
            DisplayName = "OpenAI",
            EncryptedApiKey = crypto.Encrypt("sk-1234567890abcdef"),
            Status = ProviderStatus.Connected,
        };

        var dto = ListProvidersEndpoint.ToDto(provider, crypto);

        Assert.NotNull(dto.MaskedApiKey);
        Assert.EndsWith("••••", dto.MaskedApiKey);
        Assert.True(dto.MaskedApiKey.Length > 4); // prefix + mask
    }

    [Fact]
    public void ProviderDto_ToDto_NullKey_ReturnsNullMask()
    {
        var crypto = CreateCrypto();
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = "ollama",
            DisplayName = "Local",
            EncryptedApiKey = null,
            Status = ProviderStatus.Connected,
        };

        var dto = ListProvidersEndpoint.ToDto(provider, crypto);

        Assert.Null(dto.MaskedApiKey);
    }

    [Fact]
    public void ProviderDto_ToDto_ShortKey_ReturnsBullets()
    {
        var crypto = CreateCrypto();
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = "openai",
            DisplayName = "OpenAI",
            EncryptedApiKey = crypto.Encrypt("short"),
            Status = ProviderStatus.Pending,
        };

        var dto = ListProvidersEndpoint.ToDto(provider, crypto);

        Assert.Equal("••••", dto.MaskedApiKey);
    }

    [Fact]
    public void ProviderDto_ToDto_MapsAllFields()
    {
        var crypto = CreateCrypto();
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            ProviderType = "anthropic",
            DisplayName = "Claude",
            BaseUrl = "https://api.anthropic.com",
            Status = ProviderStatus.Connected,
        };

        var dto = ListProvidersEndpoint.ToDto(provider, crypto);

        Assert.Equal(provider.Id, dto.Id);
        Assert.Equal("anthropic", dto.ProviderType);
        Assert.Equal("Claude", dto.DisplayName);
        Assert.Equal("https://api.anthropic.com", dto.BaseUrl);
        Assert.Equal(ProviderStatus.Connected, dto.Status);
    }

    // ── RepositoryDto mapping ───────────────────────────────

    [Fact]
    public void RepositoryDto_FromEntity_MapsAllFields()
    {
        var repo = new Repository
        {
            Id = Guid.NewGuid(),
            Provider = "github",
            DisplayName = "My Repo",
            Url = "https://github.com/org/repo",
            Organization = "org",
            DefaultBranch = "main",
            SkillsPath = "/skills",
            Status = RepositoryStatus.Connected,
            Description = "A test repo",
            IsPrivate = true,
            Stars = 42,
        };

        var dto = RepositoryDto.FromEntity(repo);

        Assert.Equal(repo.Id, dto.Id);
        Assert.Equal("github", dto.Provider);
        Assert.Equal("My Repo", dto.DisplayName);
        Assert.Equal("https://github.com/org/repo", dto.Url);
        Assert.Equal("org", dto.Organization);
        Assert.Equal("main", dto.DefaultBranch);
        Assert.Equal("/skills", dto.SkillsPath);
        Assert.Equal(RepositoryStatus.Connected, dto.Status);
        Assert.Equal("A test repo", dto.Description);
        Assert.True(dto.IsPrivate);
        Assert.Equal(42, dto.Stars);
    }

    [Fact]
    public void RepositoryDto_FromEntity_HasToken_WhenEncryptedTokenPresent()
    {
        var repo = new Repository
        {
            Id = Guid.NewGuid(),
            Provider = "github",
            DisplayName = "Repo",
            Url = "https://github.com/test/has-token",
            EncryptedToken = new byte[] { 1, 2, 3 },
        };

        var dto = RepositoryDto.FromEntity(repo);

        Assert.True(dto.HasToken);
    }

    [Fact]
    public void RepositoryDto_FromEntity_NoToken_HasTokenIsFalse()
    {
        var repo = new Repository
        {
            Id = Guid.NewGuid(),
            Provider = "github",
            DisplayName = "Repo",
            Url = "https://github.com/test/no-token",
            EncryptedToken = null,
        };

        var dto = RepositoryDto.FromEntity(repo);

        Assert.False(dto.HasToken);
    }

    [Fact]
    public void RepositoryDto_NeverExposesEncryptedToken()
    {
        var dto = RepositoryDto.FromEntity(new Repository
        {
            Id = Guid.NewGuid(),
            Provider = "github",
            DisplayName = "Test",
            Url = "https://github.com/test/secret",
            EncryptedToken = new byte[] { 0xDE, 0xAD },
        });

        // RepositoryDto has no EncryptedToken property — only HasToken bool
        var properties = typeof(RepositoryDto).GetProperties();
        Assert.DoesNotContain(properties, p => p.Name == "EncryptedToken");
    }

    // ── Helpers ──────────────────────────────────────────────

    private static Run CreateRun()
    {
        var skillId = Guid.NewGuid();
        var providerId = Guid.NewGuid();
        return new Run
        {
            Id = Guid.NewGuid(),
            SkillId = skillId,
            Skill = new Skill
            {
                Id = skillId,
                Name = "test-skill",
                Slug = "test-skill",
                RepositoryId = Guid.NewGuid(),
                Versions = [],
            },
            ProviderId = providerId,
            Provider = new Provider
            {
                Id = providerId,
                ProviderType = "openai",
                DisplayName = "OpenAI",
            },
            Model = "gpt-4o",
        };
    }

    private static EncryptionService CreateCrypto()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new[] { KeyValuePair.Create<string, string?>("ARCTIQ_MASTER_KEY", "AABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDD") })
            .Build();
        return new EncryptionService(config);
    }
}
