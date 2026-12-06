using Microsoft.EntityFrameworkCore;
using Notifications.Application.Abstractions;
using Notifications.Infrastructure.Persistence;

namespace Api.BackgroundJobs;

public sealed class EmailOutboxProcessorWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<EmailOutboxProcessorWorker> logger)
    : BackgroundService
{
    private const int MaxAttempts = 5;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();

                var dbContext = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
                var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

                // Retry schedule (measured from CreatedAtUtc): now, +30s, +2m, +5m, +10m.
                // All attempts finish within 10 minutes, so a password-reset link (15 min)
                // is never delivered already expired. No extra column needed.
                var now = DateTime.UtcNow;
                var dueRetry1 = now.AddSeconds(-30);
                var dueRetry2 = now.AddMinutes(-2);
                var dueRetry3 = now.AddMinutes(-5);
                var dueRetry4 = now.AddMinutes(-10);

                var messages = await dbContext.EmailOutboxMessages
                    .Where(x => x.SentAtUtc == null && x.RetryCount < MaxAttempts)
                    .Where(x =>
                        x.RetryCount == 0 ||
                        (x.RetryCount == 1 && x.CreatedAtUtc <= dueRetry1) ||
                        (x.RetryCount == 2 && x.CreatedAtUtc <= dueRetry2) ||
                        (x.RetryCount == 3 && x.CreatedAtUtc <= dueRetry3) ||
                        (x.RetryCount == 4 && x.CreatedAtUtc <= dueRetry4))
                    .OrderBy(x => x.CreatedAtUtc)
                    .Take(20)
                    .ToListAsync(stoppingToken);

                foreach (var message in messages)
                {
                    try
                    {
                        await emailSender.SendAsync(
                            message.RecipientEmail,
                            message.Subject,
                            message.Body,
                            stoppingToken);

                        message.MarkAsSent(DateTime.UtcNow);
                    }
                    catch (Exception ex)
                    {
                        message.MarkAsFailed(ex.Message);

                        logger.LogError(
                            ex,
                            "Failed to send email to {RecipientEmail}",
                            message.RecipientEmail);

                        if (message.RetryCount >= MaxAttempts)
                        {
                            logger.LogError(
                                "Email to {RecipientEmail} abandoned after {MaxAttempts} attempts. Subject: {Subject}",
                                message.RecipientEmail,
                                MaxAttempts,
                                message.Subject);
                        }
                    }
                }

                await dbContext.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred while processing email outbox");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}