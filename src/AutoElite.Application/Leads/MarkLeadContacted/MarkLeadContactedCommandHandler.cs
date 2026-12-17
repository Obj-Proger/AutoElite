namespace AutoElite.Application.Leads.MarkLeadContacted;

/// <summary>Loads the lead in the caller's scope and closes its next contact as made.</summary>
internal sealed class MarkLeadContactedCommandHandler(LeadAccess leadAccess, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<MarkLeadContactedCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(MarkLeadContactedCommand command, CancellationToken cancellationToken)
    {
        var leadResult = await leadAccess.LoadAsync(command.LeadId, cancellationToken);
        if (leadResult.IsFailure)
            return Result.Failure(leadResult.Error);

        return leadResult.Value.MarkContacted(currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime);
    }
}
