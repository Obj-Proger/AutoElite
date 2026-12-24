using AutoElite.Application.Common.Pagination;

namespace AutoElite.Application.StaffTasks.GetStaffTasks;

/// <summary>Reads the page of the tasks the caller may see.</summary>
internal sealed class GetStaffTasksQueryHandler(IStaffTaskQueries taskQueries, ICurrentUser currentUser, TimeProvider timeProvider)
    : IQueryHandler<GetStaffTasksQuery, PagedList<StaffTaskListItem>>
{
    /// <inheritdoc />
    public async Task<Result<PagedList<StaffTaskListItem>>> Handle(GetStaffTasksQuery query, CancellationToken cancellationToken)
    {
        var subject = query is { SubjectKind: { } kind, SubjectId: { } id } ? EntityReference.Create(kind, id).Value : null;
        var filter = new StaffTaskListFilter(
            query.AssigneeId,
            query.Status,
            query.OverdueOnly ? timeProvider.GetUtcNow().UtcDateTime : null,
            subject,
            query.View,
            query.OpenOnly);

        return await taskQueries.GetListAsync(filter, StaffTaskReader.Of(currentUser), PageRequest.From(query), cancellationToken);
    }
}
