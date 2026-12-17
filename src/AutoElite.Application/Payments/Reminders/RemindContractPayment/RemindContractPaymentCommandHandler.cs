using AutoElite.Application.Common.Localization;
using AutoElite.Application.Contracts;
using AutoElite.Application.Notifications;

namespace AutoElite.Application.Payments.Reminders.RemindContractPayment;

/// <summary>Sends the reminder and records it on the part, so the scheduled reminder of the day does not repeat it.</summary>
internal sealed class RemindContractPaymentCommandHandler(
    ContractAccess contractAccess,
    LocalTimes localTimes,
    Notifier notifier,
    TimeProvider timeProvider) : ICommandHandler<RemindContractPaymentCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RemindContractPaymentCommand command, CancellationToken cancellationToken)
    {
        var contractResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (contractResult.IsFailure)
            return contractResult;

        var contract = contractResult.Value;
        if (contract.Status != ContractStatus.Active || !contract.Debt.IsPositive)
            return Result.Failure(ApplicationErrors.Payment.NothingToPay);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var today = await localTimes.TodayAsync(utcNow, contract.BranchId, cancellationToken);
        var subject = EntityReference.Create(EntityKind.Contract, contract.Id).Value;
        var next = contract.ScheduleOn(today).FirstOrDefault(state => !state.IsPaid);

        if (next is null)
        {
            await notifier.NotifyAsync(
                contract.StudentId, NotificationType.PaymentDue, subject, NotificationTexts.PaymentLeft, utcNow, cancellationToken,
                contract.Number, NotificationTexts.Money(contract.Debt.Amount, contract.Debt.Currency.Code));

            return Result.Success();
        }

        var part = next.Installment;
        var left = NotificationTexts.Money((part.Amount - next.Paid).Amount, part.Amount.Currency.Code);
        var textName = next.IsOverdue ? NotificationTexts.PaymentLate
            : part.DueDate == today ? NotificationTexts.PaymentDueToday
            : NotificationTexts.PaymentDue;

        await notifier.NotifyAsync(
            contract.StudentId, NotificationType.PaymentDue, subject, textName, utcNow, cancellationToken,
            contract.Number, left, part.DueDate);

        return contract.RecordReminder(part.Id, today);
    }
}
