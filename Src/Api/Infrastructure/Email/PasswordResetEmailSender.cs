using Identity.Application.Abstractions;
using Notifications.Application.Abstractions;
using Notifications.Domain.Outbox;

namespace Api.Infrastructure.Email;

/// <summary>
/// Queues the reset email in the Email Outbox instead of sending SMTP inline, so
/// /forgot-password responds in the same time whether or not the email exists,
/// and an SMTP failure never surfaces as a different HTTP response.
/// </summary>
public sealed class PasswordResetEmailSender : IPasswordResetEmailSender
{
    private readonly IEmailOutboxRepository _emailOutbox;
    private readonly INotificationsUnitOfWork _notificationsUnitOfWork;

    public PasswordResetEmailSender(
        IEmailOutboxRepository emailOutbox,
        INotificationsUnitOfWork notificationsUnitOfWork)
    {
        _emailOutbox = emailOutbox;
        _notificationsUnitOfWork = notificationsUnitOfWork;
    }

    public async Task SendAsync(
        string recipientEmail,
        string resetLink,
        CancellationToken cancellationToken = default)
    {
        const string subject = "Reset your password";

        var body = $"""
            Hello,

            We received a request to reset your password.

            Click the link below to reset your password (valid for 15 minutes):

            {resetLink}

            If you did not request a password reset, you can ignore this email.
            """;

        await _emailOutbox.AddAsync(
            new EmailOutboxMessage(
                Guid.NewGuid(),
                recipientEmail,
                subject,
                body,
                DateTime.UtcNow),
            cancellationToken);

        await _notificationsUnitOfWork.SaveChangesAsync(cancellationToken);
    }
}
