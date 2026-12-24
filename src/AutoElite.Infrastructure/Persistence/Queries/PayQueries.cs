using AutoElite.Application.Pay;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>Reads the work and the pay of the staff without tracking.</summary>
internal sealed class PayQueries(AutoEliteDbContext dbContext) : IPayQueries
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkRow>> GetWorkAsync(
        DateTime startUtc, DateTime endUtc, Guid? userId, CancellationToken cancellationToken = default)
    {
        var driving = await (
                from slot in dbContext.Set<DrivingSlot>().AsNoTracking()
                from booking in slot.Bookings
                join student in dbContext.Set<User>() on booking.StudentId equals student.Id
                where slot.Time.StartUtc >= startUtc && slot.Time.StartUtc < endUtc
                    && (userId == null || slot.InstructorId == userId)
                    && (booking.Status == DrivingBookingStatus.Completed
                        || ((booking.BurnedHours != null || booking.ChargedServiceLineId != null) && booking.ForgivenAtUtc == null))
                select new
                {
                    slot.InstructorId,
                    IsCompleted = booking.Status == DrivingBookingStatus.Completed,
                    slot.Time.StartUtc,
                    slot.Time.EndUtc,
                    Hours = booking.Status == DrivingBookingStatus.Completed ? booking.ActualHours : booking.BurnedHours,
                    student.FullName.LastName,
                    student.FullName.FirstName,
                    student.FullName.MiddleName
                })
            .ToListAsync(cancellationToken);
        var theory = await (
                from lesson in dbContext.Set<TheoryLesson>().AsNoTracking()
                join studyGroup in dbContext.Set<StudyGroup>() on lesson.GroupId equals studyGroup.Id
                where lesson.Time.StartUtc >= startUtc && lesson.Time.StartUtc < endUtc
                    && (userId == null || lesson.InstructorId == userId)
                    && lesson.Status == TheoryLessonStatus.Completed
                select new { lesson.InstructorId, lesson.Time.StartUtc, lesson.AcademicHours, studyGroup.Name })
            .ToListAsync(cancellationToken);
        var exams = await (
                from exam in dbContext.Set<Exam>().AsNoTracking()
                join studyGroup in dbContext.Set<StudyGroup>() on exam.GroupId equals studyGroup.Id
                where exam.ScheduledAtUtc >= startUtc && exam.ScheduledAtUtc < endUtc
                    && exam.ExaminerId != null && (userId == null || exam.ExaminerId == userId)
                    && exam.Status == ExamStatus.Scheduled && exam.Results.Any()
                select new { ExaminerId = exam.ExaminerId!.Value, exam.ScheduledAtUtc, exam.DurationMinutes, studyGroup.Name })
            .ToListAsync(cancellationToken);

        return
        [
            .. driving
                .Select(row => new WorkRow(
                    row.InstructorId,
                    row.IsCompleted ? PayLineKind.Driving : PayLineKind.Burnt,
                    row.StartUtc,
                    // A missed lesson charged as a service takes the instructor's time as well.
                    row.Hours ?? (decimal)(row.EndUtc - row.StartUtc).TotalHours,
                    PersonNames.Format(row.LastName, row.FirstName, row.MiddleName)!))
                .Concat(theory.Select(row => new WorkRow(
                    row.InstructorId, PayLineKind.Theory, row.StartUtc, row.AcademicHours, row.Name)))
                .Concat(exams.Select(row => new WorkRow(
                    row.ExaminerId, PayLineKind.Exam, row.ScheduledAtUtc, row.DurationMinutes / 60m, row.Name)))
                .OrderBy(row => row.StartUtc)
        ];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, int>> CountUnmarkedAsync(
        DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default)
    {
        var driving = dbContext.Set<DrivingSlot>().AsNoTracking()
            .Where(slot => slot.Status == DrivingSlotStatus.Booked && slot.Time.StartUtc >= startUtc && slot.Time.EndUtc < endUtc)
            .Select(slot => slot.InstructorId);
        var theory = dbContext.Set<TheoryLesson>().AsNoTracking()
            .Where(lesson => lesson.Status == TheoryLessonStatus.Scheduled
                && lesson.Time.StartUtc >= startUtc
                && lesson.Time.EndUtc < endUtc)
            .Select(lesson => lesson.InstructorId);

        var exams = dbContext.Set<Exam>().AsNoTracking()
            .Where(exam => exam.Status == ExamStatus.Scheduled
                && exam.ExaminerId != null
                && !exam.Results.Any()
                && exam.ScheduledAtUtc >= startUtc
                && exam.ScheduledAtUtc.AddMinutes(exam.DurationMinutes) < endUtc)
            .Select(exam => exam.ExaminerId!.Value);

        return await driving.Concat(theory).Concat(exams)
            .GroupBy(instructorId => instructorId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Key, group => group.Count, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PayRate>> GetRatesAsync(Guid? userId, CancellationToken cancellationToken = default) =>
        await dbContext.Set<PayRate>().AsNoTracking()
            .Where(rate => userId == null || rate.UserId == userId)
            .OrderByDescending(rate => rate.StartsOn)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<PayAdjustment>> GetAdjustmentsAsync(
        DateOnly month, CancellationToken cancellationToken = default) =>
        await dbContext.Set<PayAdjustment>().AsNoTracking()
            .Where(adjustment => adjustment.Month == month)
            .OrderBy(adjustment => adjustment.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<PayPeriod>> GetPeriodsAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Set<PayPeriod>().AsNoTracking().OrderBy(period => period.Month).ToListAsync(cancellationToken);
}
