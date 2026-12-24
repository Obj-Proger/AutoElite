using AutoElite.Application.StaffTasks;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeStaffTaskRepository : InMemoryRepository<StaffTask>, IStaffTaskRepository
{
    public Task<IReadOnlyList<StaffTask>> GetOverdueToRemindAsync(
        DateTime utcNow, int limit, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<StaffTask>>([
            .. Items
                .Where(task => task.Status is StaffTaskStatus.New or StaffTaskStatus.InProgress && task.DueAtUtc < utcNow && task.OverdueNotifiedAtUtc is null)
                .OrderBy(task => task.DueAtUtc)
                .Take(limit)
        ]);

    public Task<IReadOnlyList<StaffTask>> GetOpenOfSystemAsync(EntityKind subjectKind, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<StaffTask>>([
            .. Items.Where(task => task.SourceId is not null && task.Status != StaffTaskStatus.Done && task.Subject?.Kind == subjectKind)
        ]);
}
