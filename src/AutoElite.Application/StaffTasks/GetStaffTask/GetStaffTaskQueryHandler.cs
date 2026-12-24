namespace AutoElite.Application.StaffTasks.GetStaffTask;

/// <summary>Reads the card and hides a task the caller may not see as not found.</summary>
internal sealed class GetStaffTaskQueryHandler(IStaffTaskQueries taskQueries, ICurrentUser currentUser)
    : IQueryHandler<GetStaffTaskQuery, StaffTaskDetails>
{
    /// <inheritdoc />
    public async Task<Result<StaffTaskDetails>> Handle(GetStaffTaskQuery query, CancellationToken cancellationToken)
    {
        var details = await taskQueries.GetDetailsAsync(query.TaskId, cancellationToken);

        var rights = details is null
            ? StaffTaskRights.None
            : StaffTaskRights.Of(
                currentUser, details.AssigneeId, details.AssigneeBranchId, details.CreatedByUserId,
                details.Watchers.Select(watcher => watcher.Id));

        return details is not null && rights.MaySee
            ? details with { Rights = rights }
            : Result.Failure<StaffTaskDetails>(ApplicationErrors.NotFound<StaffTask>());
    }
}
