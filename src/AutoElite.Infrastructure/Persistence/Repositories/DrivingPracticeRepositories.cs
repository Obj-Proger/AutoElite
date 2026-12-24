using AutoElite.Application.DrivingPractice;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of <see cref="IPracticeProfileRepository"/>.</summary>
internal sealed class PracticeProfileRepository(AutoEliteDbContext dbContext)
    : Repository<PracticeProfile>(dbContext), IPracticeProfileRepository
{
    /// <inheritdoc />
    public async Task<PracticeProfile?> GetOfContractAsync(Guid contractId, CancellationToken cancellationToken = default) =>
        Aggregates.Local.FirstOrDefault(profile => profile.ContractId == contractId)
        ?? await WithChanges().FirstOrDefaultAsync(profile => profile.ContractId == contractId, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<PracticeProfile>> GetOfStudentAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        await WithChanges().Where(profile => profile.StudentId == studentId).ToListAsync(cancellationToken);

    private IQueryable<PracticeProfile> WithChanges() => Aggregates.Include(profile => profile.InstructorChanges);
}

/// <summary>EF Core implementation of <see cref="ITypicalWeekRepository"/>.</summary>
internal sealed class TypicalWeekRepository(AutoEliteDbContext dbContext) : Repository<TypicalWeek>(dbContext), ITypicalWeekRepository
{
    /// <inheritdoc />
    public Task<TypicalWeek?> GetOfInstructorAsync(Guid instructorId, CancellationToken cancellationToken = default) =>
        Aggregates.FirstOrDefaultAsync(week => week.InstructorId == instructorId, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TypicalWeek>> GetOpeningAutomaticallyAsync(CancellationToken cancellationToken = default) =>
        await Aggregates.Where(week => week.OpensAutomatically).OrderBy(week => week.Id).ToListAsync(cancellationToken);
}

/// <summary>EF Core implementation of <see cref="IWaitingListRepository"/>.</summary>
internal sealed class WaitingListRepository(AutoEliteDbContext dbContext)
    : Repository<WaitingListEntry>(dbContext), IWaitingListRepository
{
    /// <inheritdoc />
    public Task<WaitingListEntry?> GetOpenOfContractAsync(Guid contractId, CancellationToken cancellationToken = default) =>
        Aggregates.FirstOrDefaultAsync(
            entry => entry.ContractId == contractId && entry.Status == WaitingListStatus.Waiting, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<WaitingListEntry>> GetOpenAsync(CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(entry => entry.Status == WaitingListStatus.Waiting)
            .OrderBy(entry => entry.JoinedAtUtc)
            .ThenBy(entry => entry.Id)
            .ToListAsync(cancellationToken);
}
