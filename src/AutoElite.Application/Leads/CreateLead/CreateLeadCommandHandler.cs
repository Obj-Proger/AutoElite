using AutoElite.Application.Lists;

namespace AutoElite.Application.Leads.CreateLead;

/// <summary>
/// Creates the lead in the caller's scope, assigns the responsible manager, if any, or lets the queue give it out, and
/// plans the next contact if one is given.
/// </summary>
internal sealed class CreateLeadCommandHandler(
    IRepository<Lead> leadRepository,
    IRepository<Branch> branchRepository,
    IListItemRepository listItemRepository,
    LeadManagers leadManagers,
    LeadQueue leadQueue,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<CreateLeadCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateLeadCommand command, CancellationToken cancellationToken)
    {
        var scope = DataScope.For(currentUser);
        var branchId = command.BranchId ?? scope.HomeBranchId;
        var branchResult = await BranchChecks.CheckAsync(branchRepository, branchId, scope, cancellationToken);
        if (branchResult.IsFailure)
            return Result.Failure<Guid>(branchResult.Error);

        var managerId = command.ManagerId ?? (currentUser.IsInRole(UserRole.Manager) ? currentUser.UserId : null);
        if (managerId is { } id)
        {
            var managerResult = await leadManagers.CheckAsync(id, branchId, cancellationToken);
            if (managerResult.IsFailure)
                return Result.Failure<Guid>(managerResult.Error);
        }

        var contactResult = LeadContact.Parse(command.Phone, command.Email);
        if (contactResult.IsFailure)
            return Result.Failure<Guid>(contactResult.Error);

        var source = await listItemRepository.GetByIdAsync(command.SourceId, cancellationToken);
        if (source is null)
            return Result.Failure<Guid>(ApplicationErrors.NotFound<ListItem>());

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var leadResult = Lead.Create(
            command.ContactName,
            contactResult.Value.Phone,
            contactResult.Value.Email,
            source,
            command.DesiredCategory,
            command.Comment,
            branchId,
            currentUser.GetRequiredUserId(),
            utcNow);
        if (leadResult.IsFailure)
            return Result.Failure<Guid>(leadResult.Error);

        var lead = leadResult.Value;
        if (managerId is { } assignedId)
        {
            var assignResult = lead.AssignManager(assignedId, currentUser.GetRequiredUserId(), utcNow);
            if (assignResult.IsFailure)
                return Result.Failure<Guid>(assignResult.Error);
        }
        else
        {
            await leadQueue.AssignAsync(lead, cancellationToken);
        }

        if (command.NextContactAtUtc is { } contactAt)
        {
            var scheduleResult = lead.ScheduleNextContact(
                DateTime.SpecifyKind(contactAt.ToUniversalTime(), DateTimeKind.Utc), command.NextContactNote,
                currentUser.GetRequiredUserId(), utcNow);
            if (scheduleResult.IsFailure)
                return Result.Failure<Guid>(scheduleResult.Error);
        }

        leadRepository.Add(lead);

        return lead.Id;
    }
}
