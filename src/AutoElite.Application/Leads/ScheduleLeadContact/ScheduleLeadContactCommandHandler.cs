namespace AutoElite.Application.Leads.ScheduleLeadContact;

/// <summary>Loads the lead in the caller's scope and plans the contact on behalf of the caller.</summary>
internal sealed class ScheduleLeadContactCommandHandler(LeadAccess leadAccess, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<ScheduleLeadContactCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ScheduleLeadContactCommand command, CancellationToken cancellationToken)
    {
        var leadResult = await leadAccess.LoadAsync(command.LeadId, cancellationToken);
        if (leadResult.IsFailure)
            return Result.Failure(leadResult.Error);

        var contactAtUtc = DateTime.SpecifyKind(command.ContactAtUtc.ToUniversalTime(), DateTimeKind.Utc);

        return leadResult.Value.ScheduleNextContact(
            contactAtUtc, command.Note, currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime);
    }
}
