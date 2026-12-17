using AutoElite.Application.Common.Localization;
using AutoElite.Application.Contracts;
using AutoElite.Application.Notifications;
using AutoElite.Application.Settings;

namespace AutoElite.Application.Payments.Reminders.SendPaymentReminders;

/// <summary>Finds the parts due for a reminder or newly overdue and notifies the student or the curator.</summary>
/// <remarks>
/// A part is marked when its reminder or overdue report goes out, so each goes once. An overdue part that was missed
/// for more than <see cref="OverdueLookBackDays"/> days is not reported late; the list of debts shows it.
/// </remarks>
internal sealed class SendPaymentRemindersCommandHandler(
    SchoolSettingsProvider settingsProvider,
    IContractRepository contractRepository,
    IRepository<User> userRepository,
    LocalTimes localTimes,
    Notifier notifier,
    TimeProvider timeProvider) : ICommandHandler<SendPaymentRemindersCommand>
{
    /// <summary>The hour of the branch's day from which reminders go out.</summary>
    public const int MorningHour = 9;

    /// <summary>How many days back an overdue part is still reported.</summary>
    public const int OverdueLookBackDays = 3;

    /// <inheritdoc />
    public async Task<Result> Handle(SendPaymentRemindersCommand command, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var utcToday = DateOnly.FromDateTime(utcNow);

        // A day of slack on both sides covers branches ahead of and behind UTC.
        var contracts = await contractRepository.GetActiveWithInstallmentsDueAsync(
            utcToday.AddDays(-OverdueLookBackDays - 1), utcToday.AddDays(settings.PaymentReminderDaysBefore + 1), cancellationToken);

        foreach (var contract in contracts)
        {
            var localNow = await localTimes.ToLocalAsync(utcNow, contract.BranchId, cancellationToken);
            if (localNow.Hour < MorningHour)
                continue;

            await RemindAsync(contract, settings, DateOnly.FromDateTime(localNow), utcNow, cancellationToken);
        }

        return Result.Success();
    }

    private async Task RemindAsync(Contract contract, SchoolSettings settings, DateOnly today, DateTime utcNow, CancellationToken cancellationToken)
    {
        var subject = EntityReference.Create(EntityKind.Contract, contract.Id).Value;

        foreach (var state in contract.ScheduleOn(today).Where(state => !state.IsPaid))
        {
            var part = state.Installment;
            var left = NotificationTexts.Money((part.Amount - state.Paid).Amount, part.Amount.Currency.Code);

            if (IsAdvanceDue(part, settings.PaymentReminderDaysBefore, today))
            {
                contract.RecordReminder(part.Id, today);
                await notifier.NotifyAsync(
                    contract.StudentId, NotificationType.PaymentDue, subject, NotificationTexts.PaymentDue, utcNow, cancellationToken,
                    contract.Number, left, part.DueDate);
            }
            else if (settings.RemindOnDueDate && part.DueDate == today && part.RemindedOn != today)
            {
                contract.RecordReminder(part.Id, today);
                await notifier.NotifyAsync(
                    contract.StudentId, NotificationType.PaymentDue, subject, NotificationTexts.PaymentDueToday, utcNow, cancellationToken,
                    contract.Number, left);
            }
            else if (state.IsOverdue && part.OverdueReportedOn is null && today.DayNumber - part.DueDate.DayNumber <= OverdueLookBackDays)
            {
                contract.RecordOverdueReport(part.Id, today);
                if (!settings.NotifyCuratorOfOverdue || contract.CuratorId is not { } curatorId)
                    continue;

                var student = await userRepository.GetByIdAsync(contract.StudentId, cancellationToken);
                await notifier.NotifyAsync(
                    curatorId, NotificationType.PaymentOverdue, subject, NotificationTexts.PaymentOverdue, utcNow, cancellationToken,
                    student?.FullName.ToString() ?? string.Empty, contract.Number, left, part.DueDate);
            }
        }
    }

    /// <summary>
    /// Whether the reminder some days ahead is due: the part falls within the days, and the customer was not reminded of
    /// it within them yet.
    /// </summary>
    private static bool IsAdvanceDue(ContractInstallment part, int daysBefore, DateOnly today)
    {
        if (daysBefore <= 0 || part.DueDate <= today)
            return false;

        var windowStart = part.DueDate.AddDays(-daysBefore);

        return today >= windowStart && (part.RemindedOn is not { } reminded || reminded < windowStart);
    }
}
