using FluentValidation;

namespace Website.Application.AgentApplications.CreateAgentApplication;

public sealed class CreateAgentApplicationCommandValidator
    : AbstractValidator<CreateAgentApplicationCommand>
{
    public CreateAgentApplicationCommandValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Country)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.City)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Address)
            .NotEmpty()
            .MaximumLength(300);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(200);

        RuleFor(x => x.CountryCode)
            .NotEmpty()
            .Matches(@"\A[+]?[1-9][0-9]{0,2}\z")
            .WithMessage("Please enter a valid country code.");

        RuleFor(x => x.Phone)
            .NotEmpty()
            .MaximumLength(30)
            .Matches(@"\A[+]?[0-9]+\z")
            .WithMessage("Please enter a valid phone number.");

        RuleFor(x => x.MainIndustry)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Message)
            .NotEmpty()
            .MaximumLength(2000);
    }
}