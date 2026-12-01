using FluentValidation;
namespace Customers.Application.Commands.UpdateMyCustomerProfile;
public sealed class UpdateMyCustomerProfileCommandValidator : AbstractValidator<UpdateMyCustomerProfileCommand>
{
    public UpdateMyCustomerProfileCommandValidator()
    {
        RuleFor(x => x.OwnerPhone)
            .NotEmpty().WithMessage("Owner phone is required.")
            .Matches(@"\A[+]?[0-9]+\z").WithMessage("Please enter a valid phone number.");
    }
}
