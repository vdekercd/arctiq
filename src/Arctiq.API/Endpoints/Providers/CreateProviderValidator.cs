using FastEndpoints;
using FluentValidation;

namespace Arctiq.API.Endpoints.Providers;

public class CreateProviderValidator : Validator<CreateProviderRequest>
{
    public CreateProviderValidator()
    {
        RuleFor(x => x.ProviderType)
            .NotEmpty()
            .Must(t => t is "openai" or "anthropic" or "azure" or "ollama")
            .WithMessage("ProviderType must be one of: openai, anthropic, azure, ollama.");

        RuleFor(x => x.DisplayName)
            .NotEmpty()
            .MaximumLength(100);
    }
}
