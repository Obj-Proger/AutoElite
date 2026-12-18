using AutoElite.Application.Common.Events;
using AutoElite.Application.Common.Localization;
using AutoElite.Application.Contracts;
using AutoElite.Application.Notifications;

namespace AutoElite.Application.StudentPaths.Events;

/// <summary>
/// Asks the curator of the contract to confirm an attempt at the exam in the traffic police that the student reported.
/// A contract without a curator waits for a manager who opens the student's card.
/// </summary>
internal sealed class NotifyCuratorOfStateExamReportHandler(
    IStateExamAttemptRepository attemptRepository,
    IContractRepository contractRepository,
    IRepository<User> userRepository,
    Notifier notifier) : IDomainEventHandler<StateExamReportedDomainEvent>
{
    /// <inheritdoc />
    public async Task Handle(StateExamReportedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var attempt = await attemptRepository.GetByIdAsync(domainEvent.AttemptId, cancellationToken);
        var contract = await contractRepository.GetByIdAsync(domainEvent.ContractId, cancellationToken);
        if (attempt is null || attempt.IsConfirmed || contract?.CuratorId is not { } curatorId)
            return;

        var student = await userRepository.GetByIdAsync(domainEvent.StudentId, cancellationToken);
        await notifier.NotifyAsync(
            curatorId, NotificationType.StateExamReported, EntityReference.Create(EntityKind.Contract, contract.Id).Value,
            NotificationTexts.StateExamReported, domainEvent.OccurredOnUtc, cancellationToken,
            student?.FullName.ToString() ?? string.Empty,
            NotificationTexts.Term(attempt.Part),
            NotificationTexts.Term(attempt.Outcome),
            attempt.TakenOn);
    }
}
