using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Authentication;

/// <summary>
/// Short-lived token provider used only by the self-service "Forgot password" flow.
/// Account activation keeps the default provider (24h lifespan), so activation links are unaffected.
/// </summary>
public sealed class PasswordResetTokenProvider<TUser>(
    IDataProtectionProvider dataProtectionProvider,
    IOptions<PasswordResetTokenProviderOptions> options,
    ILogger<DataProtectorTokenProvider<TUser>> logger)
    : DataProtectorTokenProvider<TUser>(dataProtectionProvider, options, logger)
    where TUser : class
{
    public const string ProviderName = "ForgotPassword";

    public const string Purpose = "ForgotPassword";
}

public sealed class PasswordResetTokenProviderOptions : DataProtectionTokenProviderOptions
{
    public PasswordResetTokenProviderOptions()
    {
        // Distinct name => distinct data-protection purpose, so default-provider tokens
        // (activation links) are never accepted here and vice versa.
        Name = "ForgotPasswordTokenProvider";
        TokenLifespan = TimeSpan.FromMinutes(15);
    }
}
