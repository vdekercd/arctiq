using Arctiq.API.Endpoints.Repositories;
using FluentValidation.TestHelper;

namespace Arctiq.API.Tests.Endpoints.Validators;

public class CreateRepositoryValidatorTests
{
    private readonly CreateRepositoryValidator _validator = new();

    [Fact]
    public void ValidRequest_Passes()
    {
        var request = new CreateRepositoryRequest
        {
            Provider = "github",
            DisplayName = "My Repo",
            Url = "https://github.com/org/repo",
        };

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("github")]
    [InlineData("gitlab")]
    [InlineData("bitbucket")]
    [InlineData("azure-devops")]
    public void ValidProvider_Passes(string provider)
    {
        var request = new CreateRepositoryRequest
        {
            Provider = provider,
            DisplayName = "Test",
            Url = "https://example.com/repo",
        };

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveValidationErrorFor(x => x.Provider);
    }

    [Theory]
    [InlineData("")]
    [InlineData("svn")]
    [InlineData("mercurial")]
    public void InvalidProvider_Fails(string provider)
    {
        var request = new CreateRepositoryRequest
        {
            Provider = provider,
            DisplayName = "Test",
            Url = "https://example.com/repo",
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Provider);
    }

    [Fact]
    public void EmptyDisplayName_Fails()
    {
        var request = new CreateRepositoryRequest
        {
            Provider = "github",
            DisplayName = "",
            Url = "https://github.com/org/repo",
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.DisplayName);
    }

    [Fact]
    public void DisplayNameExceedingMaxLength_Fails()
    {
        var request = new CreateRepositoryRequest
        {
            Provider = "github",
            DisplayName = new string('x', 201),
            Url = "https://github.com/org/repo",
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.DisplayName);
    }

    [Fact]
    public void EmptyUrl_Fails()
    {
        var request = new CreateRepositoryRequest
        {
            Provider = "github",
            DisplayName = "Test",
            Url = "",
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Url);
    }

    [Fact]
    public void UrlExceedingMaxLength_Fails()
    {
        var request = new CreateRepositoryRequest
        {
            Provider = "github",
            DisplayName = "Test",
            Url = new string('x', 501),
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Url);
    }

    [Fact]
    public void OptionalFieldsNotRequired()
    {
        var request = new CreateRepositoryRequest
        {
            Provider = "github",
            DisplayName = "Test",
            Url = "https://github.com/org/repo",
            // All optional fields left null
        };

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
