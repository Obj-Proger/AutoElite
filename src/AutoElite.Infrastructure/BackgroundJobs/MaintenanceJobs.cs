using AutoElite.Infrastructure.AccessLog;
using AutoElite.Infrastructure.Authentication;
using AutoElite.Infrastructure.Mail;
using AutoElite.Infrastructure.Outbox;
using AutoElite.Infrastructure.Persistence;
using Hangfire;
using Microsoft.Extensions.Options;

namespace AutoElite.Infrastructure.BackgroundJobs;

/// <summary>
/// The daily clean-up of the records that served their purpose: delivered messages, the access log past the period the
/// school keeps it, and sign-in challenges and marked devices that expired.
/// </summary>
/// <param name="dbContext">The database context of the job's scope.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="options">The settings of the jobs.</param>
internal sealed class MaintenanceJobs(
    AutoEliteDbContext dbContext, TimeProvider timeProvider, IOptions<BackgroundJobsOptions> options)
{
    /// <summary>
    /// Removes the outbox messages delivered and the emails sent longer than
    /// <see cref="BackgroundJobsOptions.RetentionPeriod"/> ago; messages that wait or were given up stay, for someone to
    /// look at.
    /// </summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(60 * 60)]
    public async Task CleanUpAsync(CancellationToken cancellationToken)
    {
        var cutoffUtc = timeProvider.GetUtcNow().UtcDateTime - options.Value.RetentionPeriod;
        await dbContext.Set<OutboxMessage>()
            .Where(message => message.ProcessedOnUtc < cutoffUtc)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<QueuedEmail>()
            .Where(email => email.SentAtUtc < cutoffUtc)
            .ExecuteDeleteAsync(cancellationToken);
        await RemoveExpiredSignInRecordsAsync(cancellationToken);
    }

    /// <summary>
    /// Removes the access log older than the years the school keeps it, and the sign-in challenges and marked devices
    /// that expired a day or more ago.
    /// </summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    private async Task RemoveExpiredSignInRecordsAsync(CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var retentionYears = await dbContext.Set<SchoolSettings>().AsNoTracking()
            .Select(settings => (int?)settings.AccessLogRetentionYears)
            .FirstOrDefaultAsync(cancellationToken) ?? SchoolSettings.DefaultAccessLogRetentionYears;
        var logCutoffUtc = utcNow.AddYears(-retentionYears);
        await dbContext.Set<AccessLogRecord>()
            .Where(record => record.AtUtc < logCutoffUtc)
            .ExecuteDeleteAsync(cancellationToken);

        var expiredBeforeUtc = utcNow.AddDays(-1);
        await dbContext.Set<SignInChallenge>()
            .Where(challenge => challenge.ExpiresAtUtc < expiredBeforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<TrustedDevice>()
            .Where(device => device.ExpiresAtUtc < expiredBeforeUtc)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
