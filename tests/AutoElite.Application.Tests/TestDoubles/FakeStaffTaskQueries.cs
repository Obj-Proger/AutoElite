using AutoElite.Application.Common.Pagination;
using AutoElite.Application.StaffTasks;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>Returns seeded cards and records the list arguments; the filtering itself is the infrastructure's job.</summary>
internal sealed class FakeStaffTaskQueries : IStaffTaskQueries
{
    private readonly Dictionary<Guid, StaffTaskDetails> _details = [];

    public (StaffTaskListFilter Filter, StaffTaskReader Reader, PageRequest Page)? LastListCall { get; private set; }

    public void Seed(StaffTaskDetails details) => _details.Add(details.Id, details);

    public Task<PagedList<StaffTaskListItem>> GetListAsync(
        StaffTaskListFilter filter, StaffTaskReader reader, PageRequest page, CancellationToken cancellationToken = default)
    {
        LastListCall = (filter, reader, page);

        return Task.FromResult(PagedList<StaffTaskListItem>.Empty(page));
    }

    public Task<StaffTaskCounts> GetCountsAsync(
        StaffTaskReader reader, DateTime utcNow, CancellationToken cancellationToken = default) =>
        Task.FromResult(new StaffTaskCounts(0, 0, 0, 0, 0));

    public Task<StaffTaskDetails?> GetDetailsAsync(Guid taskId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_details.GetValueOrDefault(taskId));
}
