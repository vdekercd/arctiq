using Arctiq.API.Endpoints.Providers;
using FluentValidation.TestHelper;

namespace Arctiq.API.Tests.Endpoints.Validators;

public class CreateProviderValidatorTests
{
    private readonly CreateProviderValidator _validator = new();

    [Theory]
    [InlineData("openai")]
    [InlineData("anthropic")]
    [InlineData("azure")]
    [InlineData("ollama")]
    public void ValidProviderType_Passes(string providerType)
    {
        var request = new CreateProviderRequest
        {
            ProviderType = providerType,
            DisplayName = "Test Provider",
        };

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveValidationErrorFor(x => x.ProviderType);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("gpt")]
    public void InvalidProviderType_Fails(string providerType)
    {
        var request = new CreateProviderRequest
        {
            ProviderType = providerType,
            DisplayName = "Test",
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.ProviderType);
    }

    [Fact]
    public void EmptyDisplayName_Fails()
    {
        var request = new CreateProviderRequest
        {
            ProviderType = "openai",
            DisplayName = "",
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.DisplayName);
    }

    [Fact]
    public void DisplayNameExceedingMaxLength_Fails()
    {
        var request = new CreateProviderRequest
        {
            ProviderType = "openai",
            DisplayName = new string('x', 101),
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.DisplayName);
    }

    [Fact]
    public void ValidRequest_PassesAllRules()
    {
        var request = new CreateProviderRequest
        {
            ProviderType = "openai",
            DisplayName = "OpenAI Production",
            ApiKey = "sk-12345",
            BaseUrl = "https://api.openai.com",
        };

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
