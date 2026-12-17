namespace AutoElite.Application.Leads.RemoveLeadContact;

/// <summary>Loads the lead in the caller's scope and removes its next contact.</summary>
internal sealed class RemoveLeadContactCommandHandler(LeadAccess leadAccess, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<RemoveLeadContactCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RemoveLeadContactCommand command, CancellationToken cancellationToken)
    {
        var leadResult = await leadAccess.LoadAsync(command.LeadId, cancellationToken);
        if (leadResult.IsFailure)
            return Result.Failure(leadResult.Error);

        return leadResult.Value.RemoveNextContact(currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime);
    }
}
