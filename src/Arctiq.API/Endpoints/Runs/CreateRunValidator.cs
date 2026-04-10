using FastEndpoints;
using FluentValidation;

namespace Arctiq.API.Endpoints.Runs;

public class CreateRunValidator : Validator<CreateRunRequest>
{
    public CreateRunValidator()
    {
        RuleFor(x => x.SkillId).NotEmpty();
        RuleFor(x => x.ProviderId).NotEmpty();
        RuleFor(x => x.Model).NotEmpty().MaximumLength(200);
    }
}
