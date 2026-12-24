using Hangfire;
using Microsoft.Extensions.Hosting;

namespace AutoElite.Infrastructure.BackgroundJobs;

/// <summary>
/// Schedules the recurring jobs when the host starts, replacing their earlier schedules, so that the schedule in the
/// code is the one in force; times are UTC.
/// </summary>
internal sealed class RecurringJobsRegistrar(IRecurringJobManager recurringJobs) : IHostedService
{
    /// <summary>The identifier of the reminders job.</summary>
    public const string SendRemindersJobId = "send-reminders";

    /// <summary>The identifier of the overdue tasks job.</summary>
    public const string RemindOverdueStaffTasksJobId = "remind-overdue-staff-tasks";

    /// <summary>The identifier of the job that reminds managers of the leads to contact.</summary>
    public const string RemindLeadContactsJobId = "remind-lead-contacts";

    /// <summary>The identifier of the job that gives waiting leads to the managers in the queue.</summary>
    public const string AssignWaitingLeadsJobId = "assign-waiting-leads";

    /// <summary>The identifier of the clean-up job.</summary>
    public const string CleanUpJobId = "clean-up";

    /// <summary>The identifier of the job that removes stored files no document names.</summary>
    public const string RemoveOrphanFilesJobId = "remove-orphan-files";

    /// <summary>The identifier of the job that brings online payments and refunds in line with the payment service.</summary>
    public const string ReconcileOnlinePaymentsJobId = "reconcile-online-payments";

    /// <summary>The identifier of the job that reminds students of the parts of their payment schedules.</summary>
    public const string SendPaymentRemindersJobId = "send-payment-reminders";

    /// <summary>The identifier of the job that works out the stages of the students.</summary>
    public const string RefreshStudentStagesJobId = "refresh-student-stages";

    /// <summary>The identifier of the job that reminds students that the medical certificate ends.</summary>
    public const string SendMedicalCertificateRemindersJobId = "send-medical-certificate-reminders";

    /// <summary>The identifier of the job that offers free driving windows to the waiting list.</summary>
    public const string RunWaitingListJobId = "run-waiting-list";

    /// <summary>The identifier of the job that opens the windows of typical weeks.</summary>
    public const string OpenTypicalWeeksJobId = "open-typical-weeks";

    /// <summary>The identifier of the job that looks after the papers and services of vehicles.</summary>
    public const string LookAfterFleetJobId = "look-after-fleet";

    /// <summary>The identifier of the job that looks after the documents and absences of the staff.</summary>
    public const string LookAfterStaffJobId = "look-after-staff";

    private static readonly RecurringJobOptions _utc = new() { TimeZone = TimeZoneInfo.Utc };

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        recurringJobs.AddOrUpdate<SystemJobs>(
            SendRemindersJobId, jobs => jobs.SendRemindersAsync(CancellationToken.None), Cron.MinuteInterval(5), _utc);
        recurringJobs.AddOrUpdate<SystemJobs>(
            RemindOverdueStaffTasksJobId,
            jobs => jobs.RemindOverdueStaffTasksAsync(CancellationToken.None),
            Cron.MinuteInterval(5),
            _utc);
        recurringJobs.AddOrUpdate<SystemJobs>(
            RemindLeadContactsJobId, jobs => jobs.RemindLeadContactsAsync(CancellationToken.None), Cron.Minutely(), _utc);
        recurringJobs.AddOrUpdate<SystemJobs>(
            AssignWaitingLeadsJobId, jobs => jobs.AssignWaitingLeadsAsync(CancellationToken.None), Cron.Minutely(), _utc);
        recurringJobs.AddOrUpdate<SystemJobs>(
            ReconcileOnlinePaymentsJobId,
            jobs => jobs.ReconcileOnlinePaymentsAsync(CancellationToken.None),
            Cron.MinuteInterval(5),
            _utc);
        recurringJobs.AddOrUpdate<SystemJobs>(
            SendPaymentRemindersJobId, jobs => jobs.SendPaymentRemindersAsync(CancellationToken.None), Cron.Hourly(), _utc);
        recurringJobs.AddOrUpdate<SystemJobs>(
            RefreshStudentStagesJobId, jobs => jobs.RefreshStudentStagesAsync(CancellationToken.None), Cron.Hourly(), _utc);
        recurringJobs.AddOrUpdate<SystemJobs>(
            SendMedicalCertificateRemindersJobId,
            jobs => jobs.SendMedicalCertificateRemindersAsync(CancellationToken.None),
            Cron.Hourly(),
            _utc);
        recurringJobs.AddOrUpdate<SystemJobs>(
            RunWaitingListJobId, jobs => jobs.RunWaitingListAsync(CancellationToken.None), Cron.Minutely(), _utc);
        recurringJobs.AddOrUpdate<SystemJobs>(
            OpenTypicalWeeksJobId, jobs => jobs.OpenTypicalWeeksAsync(CancellationToken.None), Cron.Daily(1), _utc);
        recurringJobs.AddOrUpdate<SystemJobs>(
            LookAfterFleetJobId, jobs => jobs.LookAfterFleetAsync(CancellationToken.None), Cron.Hourly(), _utc);

        // Half an hour later, since both close and open the same windows.
        recurringJobs.AddOrUpdate<SystemJobs>(
            LookAfterStaffJobId, jobs => jobs.LookAfterStaffAsync(CancellationToken.None), Cron.Hourly(30), _utc);
        recurringJobs.AddOrUpdate<MaintenanceJobs>(
            CleanUpJobId, jobs => jobs.CleanUpAsync(CancellationToken.None), Cron.Daily(3), _utc);
        recurringJobs.AddOrUpdate<FileCleanupJob>(
            RemoveOrphanFilesJobId, job => job.RemoveOrphansAsync(CancellationToken.None), Cron.Daily(4), _utc);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
