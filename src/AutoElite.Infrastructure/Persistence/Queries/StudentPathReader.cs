using System.Globalization;
using AutoElite.Application.StudentPaths;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;
using AutoElite.Infrastructure.Persistence.Configurations;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>
/// Reads the facts of a student's way to the licence. The student and the attempts at the exam in the traffic police
/// are read as the request has changed them, saved or not, since the commands that change them work the stage out
/// before they save; the other facts are read as saved.
/// </summary>
internal sealed class StudentPathReader(AutoEliteDbContext dbContext) : IStudentPathReader
{
    /// <summary>How many of the latest practice tests are read, the most the rules of admission look back at.</summary>
    private const int TestsRead = AdmissionRules.MaxTestCount;

    /// <summary>The digits of a suggested certificate number, padded with zeros.</summary>
    private const int CertificateDigits = 6;

    /// <inheritdoc />
    public async Task<StudentPathRecords> ReadAsync(
        Contract contract, TimeZoneInfo timeZone, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(timeZone);

        var (planned, attended, held) = await TheoryAsync(contract.Id, utcNow, cancellationToken);

        var practiceHours = await dbContext.Set<Course>().AsNoTracking()
            .Where(course => course.Id == contract.CourseId)
            .Select(course => course.PracticeHours)
            .FirstOrDefaultAsync(cancellationToken);

        var booked = await (
                from slot in dbContext.Set<DrivingSlot>().AsNoTracking()
                from booking in slot.Bookings
                where booking.ContractId == contract.Id
                    && booking.Status == DrivingBookingStatus.Active
                    && slot.Time.StartUtc > utcNow
                select new { slot.Time.StartUtc, slot.Time.EndUtc })
            .ToListAsync(cancellationToken);

        List<bool> tests = await dbContext.Set<TestSession>().AsNoTracking()
            .Where(session => session.ContractId == contract.Id
                && session.ExamId == null
                && session.Status != TestSessionStatus.InProgress)
            .OrderByDescending(session => session.FinishedAtUtc)
            .ThenByDescending(session => session.Id)
            .Take(TestsRead)
            .Select(session => session.Status == TestSessionStatus.Passed)
            .ToListAsync(cancellationToken);

        var student = await dbContext.Set<User>().FindAsync([contract.StudentId], cancellationToken);

        var results = await (
                from exam in dbContext.Set<Exam>().AsNoTracking()
                from result in exam.Results
                where result.ContractId == contract.Id
                orderby exam.ScheduledAtUtc
                select new { exam.Id, exam.Kind, exam.ScheduledAtUtc, result.Passed, result.Score })
            .ToListAsync(cancellationToken);

        return new StudentPathRecords(
            planned,
            attended,
            held,
            practiceHours,
            booked.Sum(row => (decimal)(row.EndUtc - row.StartUtc).TotalHours),
            tests,
            student?.MedicalCertificate,
            [
                .. results.Select(row => new InternalExamRecord(
                    row.Id, row.Kind, DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(row.ScheduledAtUtc, timeZone)), row.Passed,
                    row.Score))
            ],
            await StateAttemptsAsync(contract.Id, cancellationToken));
    }

    /// <inheritdoc />
    public Task<int> CountOtherExamResultsAsync(
        Guid contractId, ExamKind kind, Guid exceptExamId, CancellationToken cancellationToken = default) =>
        (
            from exam in dbContext.Set<Exam>().AsNoTracking()
            from result in exam.Results
            where exam.Kind == kind && exam.Id != exceptExamId && result.ContractId == contractId
            select result)
        .CountAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<string> SuggestCertificateNumberAsync(CancellationToken cancellationToken = default)
    {
        List<string> numbers = await dbContext.Set<Contract>().AsNoTracking()
            .Where(contract => contract.CertificateNumber != null)
            .Select(contract => contract.CertificateNumber!)
            .ToListAsync(cancellationToken);

        var greatest = numbers
            .Where(number => number.Length <= 18 && number.All(char.IsAsciiDigit))
            .Select(number => long.Parse(number, CultureInfo.InvariantCulture))
            .DefaultIfEmpty(0)
            .Max();

        return (greatest + 1).ToString(CultureInfo.InvariantCulture).PadLeft(CertificateDigits, '0');
    }

    /// <inheritdoc />
    public Task<bool> CertificateNumberTakenAsync(string number, Guid exceptContractId, CancellationToken cancellationToken = default)
    {
        // ILIKE with the wildcards escaped compares the whole number, ignoring case in any alphabet.
        var pattern = number.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

        return dbContext.Set<Contract>().AsNoTracking()
            .AnyAsync(
                contract => contract.Id != exceptContractId
                    && contract.CertificateNumber != null
                    && EF.Functions.ILike(contract.CertificateNumber, pattern, "\\"),
                cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> GetOpenContractIdsAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Set<Contract>().AsNoTracking()
            .Where(contract => contract.Status == ContractStatus.Active
                || (contract.Status == ContractStatus.Completed && contract.Stage != StudentStage.Licensed))
            .OrderBy(contract => contract.Id)
            .Select(contract => contract.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> GetStudentsWithMedicalCertificateEndingAsync(
        DateOnly endsBy, CancellationToken cancellationToken = default) =>
        await dbContext.Set<User>().AsNoTracking()
            .Where(user => user.IsActive
                && user.MedicalCertificate != null
                && user.MedicalCertificate.ValidUntil <= endsBy
                && dbContext.Set<Contract>().Any(contract => contract.StudentId == user.Id && contract.Status == ContractStatus.Active))
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// The lessons of the contract's current group since the enrollment that are not cancelled, of those the lessons the
    /// student attended and those already held; a lesson is held when completed, or scheduled and over.
    /// </summary>
    private async Task<(int Planned, int Attended, int Held)> TheoryAsync(Guid contractId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var enrollment = await dbContext.Set<GroupEnrollment>().AsNoTracking()
            .Where(row => row.ContractId == contractId && row.WithdrawnAtUtc == null)
            .OrderByDescending(row => row.EnrolledAtUtc)
            .Select(row => new { GroupId = EF.Property<Guid>(row, StudyGroupConfiguration.GroupKey), row.EnrolledAtUtc })
            .FirstOrDefaultAsync(cancellationToken);
        if (enrollment is null)
            return (0, 0, 0);

        var lessons = await dbContext.Set<TheoryLesson>().AsNoTracking()
            .Where(lesson => lesson.GroupId == enrollment.GroupId
                && lesson.Time.StartUtc >= enrollment.EnrolledAtUtc
                && lesson.Status != TheoryLessonStatus.Cancelled)
            .Select(lesson => new
            {
                Held = lesson.Status == TheoryLessonStatus.Completed || lesson.Time.EndUtc <= utcNow,
                Attended = lesson.Attendance.Any(attendance => attendance.ContractId == contractId && attendance.IsPresent)
            })
            .ToListAsync(cancellationToken);

        return (lessons.Count, lessons.Count(lesson => lesson.Attended), lessons.Count(lesson => lesson.Held));
    }

    /// <summary>The confirmed attempts of the contract as the request has changed them.</summary>
    private async Task<IReadOnlyList<StateExamFact>> StateAttemptsAsync(Guid contractId, CancellationToken cancellationToken)
    {
        // Loading them tracked keeps the changes of this request; added ones are only in the change tracker.
        await dbContext.Set<StateExamAttempt>().Where(attempt => attempt.ContractId == contractId).LoadAsync(cancellationToken);

        return
        [
            .. dbContext.ChangeTracker.Entries<StateExamAttempt>()
                .Where(entry => entry.State != EntityState.Deleted && entry.State != EntityState.Detached
                    && entry.Entity.ContractId == contractId && entry.Entity.IsConfirmed)
                .Select(entry => new StateExamFact(entry.Entity.Part, entry.Entity.Outcome, entry.Entity.TakenOn))
        ];
    }
}
