using BuildingBlocks.Application;
using BuildingBlocks.Application.Exceptions;
using Identity.Application.Abstractions;
using Identity.Contracts;
using Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace Identity.Infrastructure.Authentication;

public sealed class IdentityUserService : IIdentityUserService, IActivationService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public IdentityUserService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    // Create a new Identity user.
    public async Task<Guid> CreateUserAsync(string email, bool isInternal, string? phone, CancellationToken ct = default)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            Kind = isInternal
                ? UserKind.Internal
                : UserKind.Customer,
            IsActive = true,
            PhoneNumber = phone
        };

        var result = await _userManager.CreateAsync(user);

        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));

            if (result.Errors.Any(e =>
                e.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                throw new ConflictException(errors);
            }

            throw new InvalidOperationException(
                $"Failed to create identity user: {errors}");
        }

        return user.Id;
    }

    // Validate user credentials.
    public async Task<Guid?> ValidateCredentialsAsync(string email, string password, CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(email);

        if (user is null || !user.IsActive)
            return null;

        var valid = await _userManager.CheckPasswordAsync(user, password);

        return valid ? user.Id : null;

    }

    // Activate or deactivate a user.
    public async Task SetUserStatusAsync(Guid userId, bool isActive, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
            return;

        if (user.IsActive == isActive)
            return;

        user.IsActive = isActive;

        await _userManager.UpdateAsync(user);
    }

    // Check if a user is active.
    public async Task<bool> IsActiveAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        return user is not null && user.IsActive;
    }

    // Update the user's email.
    public async Task<IdentityUserOperationResult> UpdateEmailAsync(Guid userId, string email, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
            return new IdentityUserOperationResult(false, "Identity user not found.");

        user.Email = email;
        user.UserName = email;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));

            return new IdentityUserOperationResult(false, errors);
        }

        return new IdentityUserOperationResult(true);
    }

    // Reset the user's password.
    // To be revised

    public async Task<IdentityUserOperationResult> ResetPasswordAsync(Guid userId, string newPassword, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
            return new IdentityUserOperationResult(false, "Identity user not found.");


        var token = await _userManager.GeneratePasswordResetTokenAsync(user);

        var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                "; ",
                result.Errors.Select(e => e.Description));

            return new IdentityUserOperationResult(false, errors);
        }

        return new IdentityUserOperationResult(true);
    }

    // Updates the user's password.
    public async Task<IdentityUserOperationResult> UpdatePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
            return new IdentityUserOperationResult(false, "Identity user not found.");

        var result = await _userManager.ChangePasswordAsync(
            user,
            currentPassword,
            newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                "; ",
                result.Errors.Select(e => e.Description));

            return new IdentityUserOperationResult(false, errors);

        }

        return new IdentityUserOperationResult(true);
    }

    // Delete the Identity user.
    public async Task<IdentityUserOperationResult> DeleteUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
            return new IdentityUserOperationResult(
                false,
                "Identity user not found.");

        var result = await _userManager.DeleteAsync(user);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                "; ",
                result.Errors.Select(e => e.Description));

            return new IdentityUserOperationResult(
                false,
                errors);
        }

        return new IdentityUserOperationResult(true);
    }

    public async Task<string> GenerateActivationTokenAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
            throw new InvalidOperationException(
                "Identity user not found.");

        return await _userManager.GeneratePasswordResetTokenAsync(user);
    }
    public async Task<IdentityUserOperationResult> ActivateUserAsync(
    Guid userId,
    string activationToken,
    string newPassword,
    CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return new IdentityUserOperationResult(
                false,
                "Identity user not found.");
        }

        var result = await _userManager.ResetPasswordAsync(
            user,
            activationToken,
            newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                "; ",
                result.Errors.Select(e => e.Description));

            return new IdentityUserOperationResult(
                false,
                errors);
        }

        user.IsActive = true;

        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            var errors = string.Join(
                "; ",
                updateResult.Errors.Select(e => e.Description));

            return new IdentityUserOperationResult(
                false,
                errors);
        }

        return new IdentityUserOperationResult(true);
    }
    public async Task<(Guid UserId, string Email, string ResetToken)?> GeneratePasswordResetTokenAsync(
    string email,
    CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(email);

        if (user is null || !user.IsActive)
            return null;

        // Short-lived (15 min) token, separate from the 24h activation token.
        var token = await _userManager.GenerateUserTokenAsync(
            user,
            PasswordResetTokenProvider<ApplicationUser>.ProviderName,
            PasswordResetTokenProvider<ApplicationUser>.Purpose);

        return (
            user.Id,
            user.Email!,
            token);

    }
    public async Task<IdentityUserOperationResult> ResetPasswordWithTokenAsync(
    Guid userId,
    string resetToken,
    string newPassword,
    CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(
            userId.ToString());

        if (user is null)
        {
            return new IdentityUserOperationResult(
                false,
                "Identity user not found.");
        }

        var isValid = await _userManager.VerifyUserTokenAsync(
            user,
            PasswordResetTokenProvider<ApplicationUser>.ProviderName,
            PasswordResetTokenProvider<ApplicationUser>.Purpose,
            resetToken);

        if (!isValid)
        {
            return new IdentityUserOperationResult(
                false,
                "Invalid token.");
        }

        // Token verified: apply the new password through Identity's standard reset path
        // (validates the password policy and rotates the security stamp, which makes the
        // forgot-password token single-use).
        var internalToken = await _userManager.GeneratePasswordResetTokenAsync(user);

        var result = await _userManager.ResetPasswordAsync(
            user,
            internalToken,
            newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                "; ",
                result.Errors.Select(e => e.Description));

            return new IdentityUserOperationResult(
                false,
                errors);
        }

        return new IdentityUserOperationResult(true);
    }

}

