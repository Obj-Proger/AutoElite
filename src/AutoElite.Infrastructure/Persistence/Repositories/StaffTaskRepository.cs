using AutoElite.Application.StaffTasks;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads and adds staff tasks with their comments.</summary>
internal sealed class StaffTaskRepository(AutoEliteDbContext dbContext)
    : Repository<StaffTask>(dbContext), IStaffTaskRepository
{
    /// <inheritdoc />
    public override Task<StaffTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Aggregates.Include(task => task.Comments).FirstOrDefaultAsync(task => task.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<StaffTask>> GetOverdueToRemindAsync(
        DateTime utcNow, int limit, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(task => task.Status != StaffTaskStatus.Done && task.Status != StaffTaskStatus.OnReview
                && task.DueAtUtc < utcNow && task.OverdueNotifiedAtUtc == null)
            .OrderBy(task => task.DueAtUtc)
            .ThenBy(task => task.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<StaffTask>> GetOpenOfSystemAsync(
        EntityKind subjectKind, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(task => task.SourceId != null && task.Status != StaffTaskStatus.Done && task.Subject!.Kind == subjectKind)
            .ToListAsync(cancellationToken);
}
