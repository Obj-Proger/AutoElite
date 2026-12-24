namespace AutoElite.Application.StaffTasks.GetStaffTaskCounts;

/// <summary>Counts the tasks the caller may see.</summary>
internal sealed class GetStaffTaskCountsQueryHandler(IStaffTaskQueries taskQueries, ICurrentUser currentUser, TimeProvider timeProvider)
    : IQueryHandler<GetStaffTaskCountsQuery, StaffTaskCounts>
{
    /// <inheritdoc />
    public async Task<Result<StaffTaskCounts>> Handle(GetStaffTaskCountsQuery query, CancellationToken cancellationToken) =>
        await taskQueries.GetCountsAsync(StaffTaskReader.Of(currentUser), timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
}
