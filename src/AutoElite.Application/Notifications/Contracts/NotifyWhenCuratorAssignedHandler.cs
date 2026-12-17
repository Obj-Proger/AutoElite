using AutoElite.Application.Common.Events;
using AutoElite.Application.Common.Localization;
using AutoElite.Application.Users;

namespace AutoElite.Application.Notifications.Contracts;

/// <summary>
/// Tells a manager that a student was handed over to them, unless they took the student themselves, and tells the
/// student that their manager changed; the first curator of a new contract is no change for the student.
/// </summary>
internal sealed class NotifyWhenCuratorAssignedHandler(IUserRepository userRepository, Notifier notifier)
    : IDomainEventHandler<ContractCuratorAssignedDomainEvent>
{
    /// <inheritdoc />
    public async Task Handle(ContractCuratorAssignedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var tellsCurator = domainEvent.AssignedByUserId != domainEvent.CuratorId;
        var tellsStudent = domainEvent.PreviousCuratorId is not null;
        if (!tellsCurator && !tellsStudent)
            return;

        var users = await userRepository.GetByIdsAsync([domainEvent.StudentId, domainEvent.CuratorId], cancellationToken);
        var student = users.FirstOrDefault(user => user.Id == domainEvent.StudentId);
        var curator = users.FirstOrDefault(user => user.Id == domainEvent.CuratorId);
        if (student is null || curator is null)
            return;

        var subject = EntityReference.Create(EntityKind.Contract, domainEvent.ContractId).Value;
        if (tellsCurator)
        {
            await notifier.NotifyAsync(
                curator.Id, NotificationType.StudentHandedOver, subject, NotificationTexts.StudentHandedOver,
                domainEvent.OccurredOnUtc, cancellationToken, student.FullName.ToString());
        }

        if (tellsStudent)
        {
            await notifier.NotifyAsync(
                student.Id, NotificationType.CuratorChanged, subject, NotificationTexts.CuratorChanged,
                domainEvent.OccurredOnUtc, cancellationToken, curator.FullName.ToString());
        }
    }
}
