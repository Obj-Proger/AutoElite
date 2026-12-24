using AutoElite.Application.Common.Authorization;
using AutoElite.Application.DrivingPractice;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>Practice profiles kept in memory.</summary>
internal sealed class FakePracticeProfileRepository : InMemoryRepository<PracticeProfile>, IPracticeProfileRepository
{
    public Task<PracticeProfile?> GetOfContractAsync(Guid contractId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.SingleOrDefault(profile => profile.ContractId == contractId));

    public Task<IReadOnlyList<PracticeProfile>> GetOfStudentAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PracticeProfile>>([.. Items.Where(profile => profile.StudentId == studentId)]);
}

/// <summary>Typical weeks kept in memory.</summary>
internal sealed class FakeTypicalWeekRepository : InMemoryRepository<TypicalWeek>, ITypicalWeekRepository
{
    public Task<TypicalWeek?> GetOfInstructorAsync(Guid instructorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.SingleOrDefault(week => week.InstructorId == instructorId));

    public Task<IReadOnlyList<TypicalWeek>> GetOpeningAutomaticallyAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TypicalWeek>>([.. Items.Where(week => week.OpensAutomatically)]);
}

/// <summary>The waiting list kept in memory.</summary>
internal sealed class FakeWaitingListRepository : InMemoryRepository<WaitingListEntry>, IWaitingListRepository
{
    public Task<WaitingListEntry?> GetOpenOfContractAsync(Guid contractId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.SingleOrDefault(entry => entry.ContractId == contractId && entry.Status == WaitingListStatus.Waiting));

    public Task<IReadOnlyList<WaitingListEntry>> GetOpenAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<WaitingListEntry>>(
            [.. Items.Where(entry => entry.Status == WaitingListStatus.Waiting).OrderBy(entry => entry.JoinedAtUtc)]);
}

/// <summary>Reads the practice from the slots in memory; the lists of people are seeded.</summary>
internal sealed class FakeDrivingPracticeReader(FakeDrivingSlotRepository slots) : IDrivingPracticeReader
{
    public List<InstructorOption> Options { get; } = [];

    public (Guid? InstructorId, DataScope Scope)? LastStudentsCall { get; private set; }

    public Task<IReadOnlyList<StudentLessonTime>> GetLessonsAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<StudentLessonTime>>(
        [
            .. slots.Items.SelectMany(slot => slot.Bookings
                .Where(booking => booking.StudentId == studentId && booking.Status != DrivingBookingStatus.Cancelled)
                .Select(booking => new StudentLessonTime(
                    booking.ContractId, slot.Time.StartUtc, slot.Time.EndUtc, booking.Status == DrivingBookingStatus.Active)))
        ]);

    public Task<bool> HasFreeWindowAsync(
        Guid instructorId, Contract contract, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult(slots.Items.Any(slot => slot.InstructorId == instructorId
            && slot.Status == DrivingSlotStatus.Available && slot.Time.StartUtc > fromUtc && slot.Time.StartUtc < toUtc));

    public Task<IReadOnlyList<TakenTime>> GetTakenTimesAsync(
        Guid instructorId, Guid vehicleId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TakenTime>>(
        [
            .. slots.Items
                .Where(slot => slot.InstructorId == instructorId
                    || (slot.VehicleId == vehicleId && slot.Status != DrivingSlotStatus.Withdrawn))
                .Select(slot => new TakenTime(
                    slot.Time, slot.Status == DrivingSlotStatus.Withdrawn, slot.InstructorId == instructorId))
        ]);

    public Task<IReadOnlyList<InstructorOption>> GetInstructorOptionsAsync(
        Guid? branchId,
        LicenseCategory category,
        Transmission transmission,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<InstructorOption>>(Options);

    public Task<IReadOnlyList<PracticeStudentItem>> GetStudentsAsync(
        Guid? instructorId, DataScope scope, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        LastStudentsCall = (instructorId, scope);

        return Task.FromResult<IReadOnlyList<PracticeStudentItem>>([]);
    }

    public Task<ScheduleColumns> GetScheduleColumnsAsync(DataScope scope, CancellationToken cancellationToken = default) =>
        Task.FromResult(new ScheduleColumns([], []));

    public Task<IReadOnlyDictionary<Guid, PersonItem>> GetPeopleAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<Guid, PersonItem>>(
            userIds.ToDictionary(id => id, id => new PersonItem(id, $"Person {id}", null)));

    public Task<bool> HasTaughtAsync(Guid contractId, Guid instructorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(slots.Items.Any(slot => slot.InstructorId == instructorId
            && slot.Bookings.Any(booking => booking.ContractId == contractId && booking.Status != DrivingBookingStatus.Cancelled)));
}
