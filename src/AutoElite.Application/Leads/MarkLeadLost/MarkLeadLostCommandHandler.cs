using AutoElite.Application.Lists;

namespace AutoElite.Application.Leads.MarkLeadLost;

/// <summary>Marks the lead lost on behalf of the caller; the domain checks the reason and the comment.</summary>
internal sealed class MarkLeadLostCommandHandler(
    LeadAccess leadAccess,
    IListItemRepository listItemRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<MarkLeadLostCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(MarkLeadLostCommand command, CancellationToken cancellationToken)
    {
        var leadResult = await leadAccess.LoadAsync(command.LeadId, cancellationToken);
        if (leadResult.IsFailure)
            return Result.Failure(leadResult.Error);

        var reason = await listItemRepository.GetByIdAsync(command.ReasonId, cancellationToken);
        if (reason is null)
            return Result.Failure(ApplicationErrors.NotFound<ListItem>());

        return leadResult.Value.MarkLost(
            reason, command.Comment, currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime);
    }
}
