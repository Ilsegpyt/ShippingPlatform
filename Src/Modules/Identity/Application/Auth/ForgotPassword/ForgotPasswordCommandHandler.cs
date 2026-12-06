using BuildingBlocks.Application;
using Identity.Application.Abstractions;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Identity.Application.Auth.ForgotPassword;

public sealed class ForgotPasswordCommandHandler
    : IRequestHandler<ForgotPasswordCommand, Result>
{
    // Max reset emails per address per window.
    private const int MaxRequestsPerEmail = 3;
    private static readonly TimeSpan EmailWindow = TimeSpan.FromHours(1);

    private readonly IIdentityUserService _identityUsers;
    private readonly IPasswordResetEmailSender _passwordResetEmailSender;
    private readonly IMemoryCache _cache;
    private readonly ForgotPasswordOptions _options;

    public ForgotPasswordCommandHandler(
        IIdentityUserService identityUsers,
        IPasswordResetEmailSender passwordResetEmailSender,
        IMemoryCache cache,
        IOptions<ForgotPasswordOptions> options)
    {
        _identityUsers = identityUsers;
        _passwordResetEmailSender = passwordResetEmailSender;
        _cache = cache;
        _options = options.Value;
    }

    public async Task<Result> Handle(
        ForgotPasswordCommand request,
        CancellationToken ct)
    {
        // Counted BEFORE checking whether the email exists, and over the limit we
        // silently skip sending (same 200 response), so the limit never reveals
        // which emails are registered.
        if (IsEmailOverLimit(request.Email))
        {
            return Result.Success();
        }

        var result =
            await _identityUsers.GeneratePasswordResetTokenAsync(
                request.Email,
                ct);

        if (result is null)
        {
            // Do not reveal whether the email exists.
            return Result.Success();
        }

        var resetLink =
            $"{_options.FrontendBaseUrl.TrimEnd('/')}" +
            $"/reset-password" +
            $"?userId={result.Value.UserId}" +
            $"&token={Uri.EscapeDataString(result.Value.ResetToken)}";

        await _passwordResetEmailSender.SendAsync(
            result.Value.Email,
            resetLink,
            ct);

        return Result.Success();
    }

    private bool IsEmailOverLimit(string email)
    {
        var key = $"forgot-password:{email.Trim().ToUpperInvariant()}";

        // Fixed window: the hour starts at the first request for this email.
        var counter = _cache.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = EmailWindow;
            return new RequestCounter();
        })!;

        return Interlocked.Increment(ref counter.Count) > MaxRequestsPerEmail;
    }

    private sealed class RequestCounter
    {
        public int Count;
    }
}
