using FluentValidation;

namespace Identity.Application.InternalUsers.ChangeInternalUserRole;

public sealed class ChangeInternalUserRoleValidator
    : AbstractValidator<ChangeInternalUserRoleCommand>
{
    public ChangeInternalUserRoleValidator()
    {
        RuleFor(x => x.InternalUserId)
            .NotEmpty();

        RuleFor(x => x.RoleId)
            .NotEmpty();
    }
}
