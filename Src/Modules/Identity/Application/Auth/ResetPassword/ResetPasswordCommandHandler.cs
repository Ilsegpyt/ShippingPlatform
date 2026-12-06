using BuildingBlocks.Application;
using Identity.Application.Abstractions;
using MediatR;

namespace Identity.Application.Auth.ResetPassword;

public sealed class ResetPasswordCommandHandler
    : IRequestHandler<ResetPasswordCommand, Result>
{
    private readonly IIdentityUserService _identityUsers;
    private readonly ITokenService _tokens;
    private readonly IIdentityUnitOfWork _unitOfWork;

    public ResetPasswordCommandHandler(
        IIdentityUserService identityUsers,
        ITokenService tokens,
        IIdentityUnitOfWork unitOfWork)
    {
        _identityUsers = identityUsers;
        _tokens = tokens;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        ResetPasswordCommand request,
        CancellationToken ct)
    {
        var result = await _identityUsers.ResetPasswordWithTokenAsync(
            request.UserId,
            request.ResetToken,
            request.NewPassword,
            ct);

        if (!result.Succeeded)
        {
            return Result.Failure(result.Error!);
        }

        // Sign out every device: whoever had the old password loses their refresh tokens.
        // (Already-issued access tokens expire on their own within Jwt:AccessTokenMinutes.)
        await _tokens.RevokeAllForUserAsync(request.UserId, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}
