

using FluentValidation;

namespace Identity.Application.InternalUsers.CreateInternalUser;

public sealed class CreateInternalUserValidator
    : AbstractValidator<CreateInternalUserCommand>
{
    public CreateInternalUserValidator()
    {
        RuleFor(x => x.Phone)
            .Matches(@"\A[+]?[0-9]+\z")
            .WithMessage("Please enter a valid phone number.")
            .When(x => !string.IsNullOrEmpty(x.Phone));
            
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.RoleId)
            .NotEmpty();
    }
}
