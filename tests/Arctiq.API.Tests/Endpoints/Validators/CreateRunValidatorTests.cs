using Arctiq.API.Endpoints.Runs;
using FluentValidation.TestHelper;

namespace Arctiq.API.Tests.Endpoints.Validators;

public class CreateRunValidatorTests
{
    private readonly CreateRunValidator _validator = new();

    [Fact]
    public void ValidRequest_Passes()
    {
        var request = new CreateRunRequest
        {
            SkillId = Guid.NewGuid(),
            ProviderId = Guid.NewGuid(),
            Model = "gpt-4o",
        };

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void EmptySkillId_Fails()
    {
        var request = new CreateRunRequest
        {
            SkillId = Guid.Empty,
            ProviderId = Guid.NewGuid(),
            Model = "gpt-4o",
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.SkillId);
    }

    [Fact]
    public void EmptyProviderId_Fails()
    {
        var request = new CreateRunRequest
        {
            SkillId = Guid.NewGuid(),
            ProviderId = Guid.Empty,
            Model = "gpt-4o",
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.ProviderId);
    }

    [Fact]
    public void EmptyModel_Fails()
    {
        var request = new CreateRunRequest
        {
            SkillId = Guid.NewGuid(),
            ProviderId = Guid.NewGuid(),
            Model = "",
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Model);
    }

    [Fact]
    public void ModelExceedingMaxLength_Fails()
    {
        var request = new CreateRunRequest
        {
            SkillId = Guid.NewGuid(),
            ProviderId = Guid.NewGuid(),
            Model = new string('x', 201),
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Model);
    }
}
