using AutoElite.Application.StudyGroups;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads study groups with their enrollments, which the capacity and membership rules need.</summary>
internal sealed class StudyGroupRepository(AutoEliteDbContext dbContext)
    : Repository<StudyGroup>(dbContext), IStudyGroupRepository
{
    /// <inheritdoc />
    public override Task<StudyGroup?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        WithChildren().FirstOrDefaultAsync(group => group.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<StudyGroup>> GetWithCurrentMemberAsync(
        Guid contractId, CancellationToken cancellationToken = default) =>
        await WithChildren()
            .Where(group => group.Enrollments.Any(enrollment =>
                enrollment.ContractId == contractId && enrollment.WithdrawnAtUtc == null))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<StudyGroup>> GetActiveOfCourseAsync(Guid courseId, CancellationToken cancellationToken = default) =>
        await WithChildren()
            .Where(group => group.CourseId == courseId && group.IsActive)
            .OrderBy(group => group.StartDate)
            .ThenBy(group => group.Name)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<StudyGroup>> GetOfContractsAsync(
        IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken = default) =>
        await WithChildren()
            .Where(group => group.Enrollments.Any(enrollment => contractIds.Contains(enrollment.ContractId)))
            .ToListAsync(cancellationToken);

    private IQueryable<StudyGroup> WithChildren() =>
        Aggregates.Include(group => group.Enrollments).Include(group => group.OpenedTopics).AsSplitQuery();
}
