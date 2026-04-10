using Arctiq.API.Data.Entities;

namespace Arctiq.API.Tests.Data.Entities;

public class StatusConstantsTests
{
    [Fact]
    public void ProviderStatus_HasExpectedValues()
    {
        Assert.Equal("pending", ProviderStatus.Pending);
        Assert.Equal("connected", ProviderStatus.Connected);
        Assert.Equal("error", ProviderStatus.Error);
    }

    [Fact]
    public void RunStatus_HasExpectedValues()
    {
        Assert.Equal("draft", RunStatus.Draft);
        Assert.Equal("running", RunStatus.Running);
        Assert.Equal("completed", RunStatus.Completed);
        Assert.Equal("failed", RunStatus.Failed);
    }

    [Fact]
    public void CaseResultStatus_HasExpectedValues()
    {
        Assert.Equal("pending", CaseResultStatus.Pending);
        Assert.Equal("running", CaseResultStatus.Running);
        Assert.Equal("done", CaseResultStatus.Done);
        Assert.Equal("failed", CaseResultStatus.Failed);
    }

    [Fact]
    public void RepositoryStatus_HasExpectedValues()
    {
        Assert.Equal("pending", RepositoryStatus.Pending);
        Assert.Equal("connected", RepositoryStatus.Connected);
        Assert.Equal("error", RepositoryStatus.Error);
    }

    [Fact]
    public void StatusValues_AreLowercase()
    {
        // Ensure all status values are lowercase (important for DB consistency)
        var allStatuses = new[]
        {
            ProviderStatus.Pending, ProviderStatus.Connected, ProviderStatus.Error,
            RunStatus.Draft, RunStatus.Running, RunStatus.Completed, RunStatus.Failed,
            CaseResultStatus.Pending, CaseResultStatus.Running, CaseResultStatus.Done, CaseResultStatus.Failed,
            RepositoryStatus.Pending, RepositoryStatus.Connected, RepositoryStatus.Error,
        };

        foreach (var status in allStatuses)
            Assert.Equal(status.ToLowerInvariant(), status);
    }
}
