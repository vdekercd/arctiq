using FastEndpoints;
using FluentValidation;

namespace Arctiq.API.Endpoints.Repositories;

public class CreateRepositoryValidator : Validator<CreateRepositoryRequest>
{
    public CreateRepositoryValidator()
    {
        RuleFor(x => x.Provider)
            .NotEmpty()
            .Must(p => p is "github" or "gitlab" or "bitbucket" or "azure-devops")
            .WithMessage("Provider must be one of: github, gitlab, bitbucket, azure-devops.");

        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Url).NotEmpty().MaximumLength(500);
    }
}
