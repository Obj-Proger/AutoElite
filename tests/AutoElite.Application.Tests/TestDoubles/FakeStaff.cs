using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Staff;
using AutoElite.Domain.Entities;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>The papers of the staff kept in memory.</summary>
internal sealed class FakeStaffPaperRepository : InMemoryRepository<StaffPaper>, IStaffPaperRepository
{
    public Task<IReadOnlyList<StaffPaper>> GetOfKindAsync(Guid userId, Guid kindId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<StaffPaper>>([.. Items.Where(paper => paper.UserId == userId && paper.KindId == kindId)]);

    public Task<IReadOnlyList<StaffPaper>> GetEndingAsync(
        DateOnly endsBy, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<StaffPaper>>(
            [.. Items.Where(paper => paper.ValidUntil <= endsBy)]);
}

/// <summary>The absences of the staff kept in memory.</summary>
internal sealed class FakeStaffAbsenceRepository : InMemoryRepository<StaffAbsence>, IStaffAbsenceRepository
{
    public Task<IReadOnlyList<StaffAbsence>> GetOpenOfUserAsync(
        Guid userId, DateOnly from, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<StaffAbsence>>(
            [.. Items.Where(absence => absence.UserId == userId && absence.IsOpen && absence.Until >= from)]);

    public Task<bool> HasOverlapAsync(
        Guid userId, DateOnly from, DateOnly until, Guid? exceptId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Any(absence => absence.UserId == userId
            && absence.IsOpen && absence.Id != exceptId && absence.From <= until && from <= absence.Until));

    public Task<IReadOnlySet<Guid>> GetAwayOnAsync(DateOnly day, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlySet<Guid>>(
            Items.Where(absence => absence.IsAwayOn(day)).Select(absence => absence.UserId).ToHashSet());
}

/// <summary>Staff queries that return what the test prepared.</summary>
internal sealed class FakeStaffQueries : IStaffQueries
{
    public List<StaffRow> Rows { get; } = [];

    public List<AbsenceRow> Absences { get; } = [];

    public int OpenTasks { get; set; }

    public (AbsenceFilter Filter, DataScope Scope)? LastAbsenceCall { get; private set; }

    public Task<IReadOnlyList<StaffRow>> GetListAsync(
        StaffFilter filter, DataScope scope, DateTime utcNow, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<StaffRow>>(
            [.. Rows.Where(row => filter.Role is not { } role || row.Person.Roles.Contains(role))]);

    public Task<StaffRow?> GetAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        Task.FromResult(Rows.SingleOrDefault(row => row.Person.Id == userId));

    public Task<IReadOnlyList<AbsenceRow>> GetAbsencesAsync(
        AbsenceFilter filter, DataScope scope, CancellationToken cancellationToken = default)
    {
        LastAbsenceCall = (filter, scope);

        return Task.FromResult<IReadOnlyList<AbsenceRow>>([.. Absences]);
    }

    public Task<int> CountOpenTasksAsync(Guid userId, DateTime dueBeforeUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult(OpenTasks);

    public Task<InstructorWork> GetInstructorWorkAsync(
        Guid userId, DateTime recentSinceUtc, int reviewCount, CancellationToken cancellationToken = default) =>
        Task.FromResult(new InstructorWork([], 3, new InstructorRatings(4.5m, 2, null, [])));
}
