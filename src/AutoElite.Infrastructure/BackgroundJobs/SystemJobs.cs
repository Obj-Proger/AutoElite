using AutoElite.Application.Common.Messaging;
using AutoElite.Application.DrivingPractice;
using AutoElite.Application.Leads.AssignWaitingLeads;
using AutoElite.Application.Leads.RemindLeadContacts;
using AutoElite.Application.Notifications.SendReminders;
using AutoElite.Application.Payments.Online.ReconcileOnlinePayments;
using AutoElite.Application.Payments.Reminders.SendPaymentReminders;
using AutoElite.Application.Staff;
using AutoElite.Application.StaffTasks.RemindOverdueStaffTasks;
using AutoElite.Application.StudentPaths.Jobs;
using AutoElite.Application.Vehicles;
using Hangfire;

namespace AutoElite.Infrastructure.BackgroundJobs;

/// <summary>
/// The scheduled jobs that send system commands of the application (D-058). Hangfire runs each in a scope of its own,
/// which is no request, so the host's <see cref="ICurrentUser"/> reports the system there.
/// </summary>
/// <remarks>
/// The commands must not overlap, so a run waits for the one before; a failed run is not retried, since the next one
/// comes within minutes and does the same work. A failure is thrown, so that Hangfire shows it among the failed jobs.
/// </remarks>
/// <param name="dispatcher">The dispatcher of the application.</param>
internal sealed class SystemJobs(IDispatcher dispatcher)
{
    /// <summary>How long a run waits for the one before it to finish, in seconds.</summary>
    private const int OverlapTimeoutSeconds = 10 * 60;

    /// <summary>Reminds the participants of upcoming lessons and exams.</summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(OverlapTimeoutSeconds)]
    public Task SendRemindersAsync(CancellationToken cancellationToken) =>
        SendAsync(new SendRemindersCommand(), cancellationToken);

    /// <summary>Reminds the assignees of overdue staff tasks.</summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(OverlapTimeoutSeconds)]
    public Task RemindOverdueStaffTasksAsync(CancellationToken cancellationToken) =>
        SendAsync(new RemindOverdueStaffTasksCommand(), cancellationToken);

    /// <summary>Reminds the managers of the leads they are due to contact.</summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(OverlapTimeoutSeconds)]
    public Task RemindLeadContactsAsync(CancellationToken cancellationToken) =>
        SendAsync(new RemindLeadContactsCommand(), cancellationToken);

    /// <summary>Gives the leads that wait for a manager to the managers next in the queue.</summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(OverlapTimeoutSeconds)]
    public Task AssignWaitingLeadsAsync(CancellationToken cancellationToken) =>
        SendAsync(new AssignWaitingLeadsCommand(), cancellationToken);

    /// <summary>Brings online payments and refunds in line with the payment service and sends settlement receipts.</summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(OverlapTimeoutSeconds)]
    public Task ReconcileOnlinePaymentsAsync(CancellationToken cancellationToken) =>
        SendAsync(new ReconcileOnlinePaymentsCommand(), cancellationToken);

    /// <summary>Reminds students of the parts of their payment schedules and curators of overdue parts.</summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(OverlapTimeoutSeconds)]
    public Task SendPaymentRemindersAsync(CancellationToken cancellationToken) =>
        SendAsync(new SendPaymentRemindersCommand(), cancellationToken);

    /// <summary>Works out the stage of every contract that may still move on.</summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(OverlapTimeoutSeconds)]
    public Task RefreshStudentStagesAsync(CancellationToken cancellationToken) =>
        SendAsync(new RefreshStudentStagesCommand(), cancellationToken);

    /// <summary>Reminds students and their curators that the medical certificate ends.</summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(OverlapTimeoutSeconds)]
    public Task SendMedicalCertificateRemindersAsync(CancellationToken cancellationToken) =>
        SendAsync(new SendMedicalCertificateRemindersCommand(), cancellationToken);

    /// <summary>Offers the free driving windows to the students of the waiting list.</summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(OverlapTimeoutSeconds)]
    public Task RunWaitingListAsync(CancellationToken cancellationToken) =>
        SendAsync(new RunWaitingListCommand(), cancellationToken);

    /// <summary>Opens the driving windows of the typical weeks of instructors.</summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(OverlapTimeoutSeconds)]
    public Task OpenTypicalWeeksAsync(CancellationToken cancellationToken) =>
        SendAsync(new OpenTypicalWeeksCommand(), cancellationToken);

    /// <summary>Reminds of papers and services of vehicles, and closes the windows of vehicles that cannot be used.</summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(OverlapTimeoutSeconds)]
    public Task LookAfterFleetAsync(CancellationToken cancellationToken) =>
        SendAsync(new LookAfterFleetCommand(), cancellationToken);

    /// <summary>Reminds of the documents of the staff, and closes the windows of instructors without a licence.</summary>
    /// <param name="cancellationToken">The token Hangfire cancels when the server stops.</param>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(OverlapTimeoutSeconds)]
    public Task LookAfterStaffAsync(CancellationToken cancellationToken) =>
        SendAsync(new LookAfterStaffCommand(), cancellationToken);

    private async Task SendAsync(ICommand command, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"{command.GetType().Name} failed: [{result.Error.Code}] {result.Error.Message}");
        }
    }
}
