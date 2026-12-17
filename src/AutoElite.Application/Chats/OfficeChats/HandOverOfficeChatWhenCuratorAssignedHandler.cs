using AutoElite.Application.Common.Events;
using AutoElite.Application.Contracts;

namespace AutoElite.Application.Chats.OfficeChats;

/// <summary>
/// Passes the office chat of a student to the student's new curator, with its whole history. A chat not opened yet is
/// left to be created on first use; an assignment that is no longer the student's current curator changes nothing, so
/// a late or repeated delivery is harmless.
/// </summary>
internal sealed class HandOverOfficeChatWhenCuratorAssignedHandler(IChatRepository chatRepository, IContractQueries contractQueries)
    : IDomainEventHandler<ContractCuratorAssignedDomainEvent>
{
    /// <inheritdoc />
    public async Task Handle(ContractCuratorAssignedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var curator = await contractQueries.GetStudentCuratorAsync(domainEvent.StudentId, cancellationToken);
        if (curator?.Id != domainEvent.CuratorId)
            return;

        var chat = await chatRepository.GetDirectAsync(Chat.BuildOfficeKey(domainEvent.StudentId), cancellationToken);
        chat?.HandOver(domainEvent.StudentId, domainEvent.CuratorId, domainEvent.OccurredOnUtc);
    }
}
