using AutoElite.Application.TheoryLessons;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeTheoryLessonRepository : InMemoryRepository<TheoryLesson>, ITheoryLessonRepository
{
    public Task<bool> HasOverlapAsync(
        Guid groupId, Guid instructorId, TimeInterval time, Guid? exceptLessonId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Any(lesson =>
            lesson.Id != exceptLessonId
            && lesson.Status != TheoryLessonStatus.Cancelled
            && (lesson.GroupId == groupId || lesson.InstructorId == instructorId)
            && lesson.Time.Overlaps(time)));

    public Task<IReadOnlyList<TheoryLesson>> GetScheduledStartingBetweenAsync(
        DateTime afterUtc, DateTime untilUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TheoryLesson>>([
            .. Items.Where(lesson =>
                lesson.Status == TheoryLessonStatus.Scheduled && lesson.Time.StartUtc > afterUtc && lesson.Time.StartUtc <= untilUtc)
        ]);

    public Task<IReadOnlyList<TheoryLesson>> GetOfGroupAsync(Guid groupId, CancellationToken cancellationToken = default) =>
        Ordered(Items.Where(lesson => lesson.GroupId == groupId));

    public Task<IReadOnlyList<TheoryLesson>> GetUpcomingOfGroupsAsync(
        IReadOnlyCollection<Guid> groupIds, DateTime afterUtc, CancellationToken cancellationToken = default) =>
        Ordered(Items.Where(lesson =>
            groupIds.Contains(lesson.GroupId) && lesson.Status != TheoryLessonStatus.Cancelled && lesson.Time.StartUtc > afterUtc));

    public Task<IReadOnlyList<TheoryLesson>> GetBusyAsync(
        TimeInterval period,
        Guid groupId,
        IReadOnlyCollection<Guid> instructorIds,
        IReadOnlyCollection<Guid> classroomIds,
        CancellationToken cancellationToken = default) =>
        Ordered(Items.Where(lesson =>
            lesson.Status != TheoryLessonStatus.Cancelled
            && lesson.Time.Overlaps(period)
            && (lesson.GroupId == groupId
                || instructorIds.Contains(lesson.InstructorId)
                || (lesson.ClassroomId is { } classroomId && classroomIds.Contains(classroomId)))));

    public Task<bool> HasClassroomOverlapAsync(
        Guid classroomId, TimeInterval time, Guid? exceptLessonId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Any(lesson =>
            lesson.Id != exceptLessonId
            && lesson.Status != TheoryLessonStatus.Cancelled
            && lesson.ClassroomId == classroomId
            && lesson.Time.Overlaps(time)));

    public Task<IReadOnlyList<TheoryLesson>> GetOfGroupsAsync(IReadOnlyCollection<Guid> groupIds, CancellationToken cancellationToken = default) =>
        Ordered(Items.Where(lesson => groupIds.Contains(lesson.GroupId)));

    public Task<IReadOnlyList<TheoryLesson>> GetWithGuestsAsync(IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken = default) =>
        Ordered(Items.Where(lesson => lesson.Guests.Any(guest => contractIds.Contains(guest.ContractId))));

    private static Task<IReadOnlyList<TheoryLesson>> Ordered(IEnumerable<TheoryLesson> lessons) =>
        Task.FromResult<IReadOnlyList<TheoryLesson>>([.. lessons.OrderBy(lesson => lesson.Time.StartUtc)]);
}
