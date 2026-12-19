using AutoElite.Application.TheoryLessons;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads theory lessons with their attendance marks.</summary>
internal sealed class TheoryLessonRepository(AutoEliteDbContext dbContext)
    : Repository<TheoryLesson>(dbContext), ITheoryLessonRepository
{
    /// <inheritdoc />
    public override Task<TheoryLesson?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        WithChildren().FirstOrDefaultAsync(lesson => lesson.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasOverlapAsync(
        Guid groupId, Guid instructorId, TimeInterval time, Guid? exceptLessonId = null,
        CancellationToken cancellationToken = default) =>
        Aggregates.AnyAsync(
            lesson => lesson.Id != exceptLessonId
                && lesson.Status != TheoryLessonStatus.Cancelled
                && (lesson.GroupId == groupId || lesson.InstructorId == instructorId)
                && lesson.Time.StartUtc < time.EndUtc
                && time.StartUtc < lesson.Time.EndUtc,
            cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TheoryLesson>> GetScheduledStartingBetweenAsync(
        DateTime afterUtc, DateTime untilUtc, CancellationToken cancellationToken = default) =>
        await WithChildren()
            .Where(lesson => lesson.Status == TheoryLessonStatus.Scheduled
                && lesson.Time.StartUtc > afterUtc
                && lesson.Time.StartUtc <= untilUtc)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TheoryLesson>> GetOfGroupAsync(Guid groupId, CancellationToken cancellationToken = default) =>
        await WithChildren()
            .Where(lesson => lesson.GroupId == groupId)
            .OrderBy(lesson => lesson.Time.StartUtc)
            .ThenBy(lesson => lesson.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TheoryLesson>> GetUpcomingOfGroupsAsync(
        IReadOnlyCollection<Guid> groupIds, DateTime afterUtc, CancellationToken cancellationToken = default) =>
        await WithChildren()
            .Where(lesson => groupIds.Contains(lesson.GroupId)
                && lesson.Status != TheoryLessonStatus.Cancelled
                && lesson.Time.StartUtc > afterUtc)
            .OrderBy(lesson => lesson.Time.StartUtc)
            .ThenBy(lesson => lesson.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TheoryLesson>> GetBusyAsync(
        TimeInterval period,
        Guid groupId,
        IReadOnlyCollection<Guid> instructorIds,
        IReadOnlyCollection<Guid> classroomIds,
        CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(lesson => lesson.Status != TheoryLessonStatus.Cancelled
                && lesson.Time.StartUtc < period.EndUtc
                && period.StartUtc < lesson.Time.EndUtc
                && (lesson.GroupId == groupId
                    || instructorIds.Contains(lesson.InstructorId)
                    || (lesson.ClassroomId != null && classroomIds.Contains(lesson.ClassroomId.Value))))
            .OrderBy(lesson => lesson.Time.StartUtc)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasClassroomOverlapAsync(
        Guid classroomId, TimeInterval time, Guid? exceptLessonId = null, CancellationToken cancellationToken = default) =>
        Aggregates.AnyAsync(
            lesson => lesson.Id != exceptLessonId
                && lesson.Status != TheoryLessonStatus.Cancelled
                && lesson.ClassroomId == classroomId
                && lesson.Time.StartUtc < time.EndUtc
                && time.StartUtc < lesson.Time.EndUtc,
            cancellationToken);

    /// <inheritdoc />
    public void Remove(TheoryLesson lesson) => Aggregates.Remove(lesson);

    private IQueryable<TheoryLesson> WithChildren() =>
        Aggregates.Include(lesson => lesson.Attendance).Include(lesson => lesson.Guests).AsSplitQuery();

    /// <inheritdoc />
    public async Task<IReadOnlyList<TheoryLesson>> GetOfGroupsAsync(
        IReadOnlyCollection<Guid> groupIds, CancellationToken cancellationToken = default) =>
        await WithChildren()
            .Where(lesson => groupIds.Contains(lesson.GroupId))
            .OrderBy(lesson => lesson.Time.StartUtc)
            .ThenBy(lesson => lesson.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TheoryLesson>> GetWithGuestsAsync(
        IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken = default) =>
        await WithChildren()
            .Where(lesson => lesson.Guests.Any(guest => contractIds.Contains(guest.ContractId)))
            .OrderBy(lesson => lesson.Time.StartUtc)
            .ThenBy(lesson => lesson.Id)
            .ToListAsync(cancellationToken);
}
