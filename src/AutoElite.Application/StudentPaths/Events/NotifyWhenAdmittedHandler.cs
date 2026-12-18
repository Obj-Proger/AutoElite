using AutoElite.Application.Common.Events;
using AutoElite.Application.Common.Localization;
using AutoElite.Application.Contracts;
using AutoElite.Application.Notifications;

namespace AutoElite.Application.StudentPaths.Events;

/// <summary>Tells the student when they first become admitted to the internal exam.</summary>
/// <remarks>The event can be delivered more than once; a repeated notification is harmless.</remarks>
internal sealed class NotifyWhenAdmittedHandler(IContractRepository contractRepository, Notifier notifier)
    : IDomainEventHandler<StudentStageChangedDomainEvent>
{
    /// <inheritdoc />
    public async Task Handle(StudentStageChangedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        if (domainEvent is not { Previous: StudentStage.Learning, Stage: StudentStage.Admitted })
            return;

        if (await contractRepository.GetByIdAsync(domainEvent.ContractId, cancellationToken) is not { } contract)
            return;

        await notifier.NotifyAsync(
            domainEvent.StudentId, NotificationType.AdmittedToExam, EntityReference.Create(EntityKind.Contract, contract.Id).Value,
            NotificationTexts.AdmittedToExam, domainEvent.OccurredOnUtc, cancellationToken, contract.Number);
    }
}
