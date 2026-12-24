using AutoElite.Application.Staff;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads, adds and removes the papers of the staff.</summary>
internal sealed class StaffPaperRepository(AutoEliteDbContext dbContext) : Repository<StaffPaper>(dbContext), IStaffPaperRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<StaffPaper>> GetOfKindAsync(
        Guid userId, Guid kindId, CancellationToken cancellationToken = default) =>
        await Aggregates.Where(paper => paper.UserId == userId && paper.KindId == kindId).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<StaffPaper>> GetEndingAsync(
        DateOnly today, DateOnly endsBy, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(paper => paper.ValidUntil >= today && paper.ValidUntil <= endsBy
                && !Aggregates.Any(later => later.UserId == paper.UserId
                    && later.KindId == paper.KindId
                    && later.Id != paper.Id
                    && (later.ValidUntil == null || later.ValidUntil > paper.ValidUntil)))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Remove(StaffPaper paper) => Aggregates.Remove(paper);
}

/// <summary>Loads and adds the absences of the staff.</summary>
internal sealed class StaffAbsenceRepository(AutoEliteDbContext dbContext)
    : Repository<StaffAbsence>(dbContext), IStaffAbsenceRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<StaffAbsence>> GetOpenOfUserAsync(
        Guid userId, DateOnly from, CancellationToken cancellationToken = default) =>
        await Open().Where(absence => absence.UserId == userId && absence.Until >= from).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasOverlapAsync(
        Guid userId, DateOnly from, DateOnly until, Guid? exceptId, CancellationToken cancellationToken = default) =>
        Open().AnyAsync(
            absence => absence.UserId == userId && absence.Id != exceptId && absence.From <= until && from <= absence.Until,
            cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlySet<Guid>> GetAwayOnAsync(DateOnly day, CancellationToken cancellationToken = default) =>
        (await Aggregates
            .Where(absence => absence.Status == AbsenceStatus.Approved && absence.From <= day && absence.Until >= day)
            .Select(absence => absence.UserId)
            .ToListAsync(cancellationToken))
        .ToHashSet();

    private IQueryable<StaffAbsence> Open() =>
        Aggregates.Where(absence => absence.Status == AbsenceStatus.Requested || absence.Status == AbsenceStatus.Approved);
}
