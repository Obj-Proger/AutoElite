namespace AutoElite.Application.TheoryLessons;

/// <summary>Loads and adds theory lessons for commands; a loaded lesson includes its attendance.</summary>
public interface ITheoryLessonRepository : IRepository<TheoryLesson>
{
    /// <summary>
    /// Determines whether another lesson that is not cancelled overlaps the time for the group or for the instructor,
    /// since neither can be in two lessons at once.
    /// </summary>
    /// <param name="groupId">The group of the lesson.</param>
    /// <param name="instructorId">The instructor of the lesson.</param>
    /// <param name="time">The time of the lesson.</param>
    /// <param name="exceptLessonId">A lesson to leave out, when that lesson is being moved.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<bool> HasOverlapAsync(
        Guid groupId, Guid instructorId, TimeInterval time, Guid? exceptLessonId = null, CancellationToken cancellationToken = default);

    /// <summary>Loads the scheduled lessons that start after one UTC time and no later than another.</summary>
    /// <param name="afterUtc">Only lessons that start later than this UTC time.</param>
    /// <param name="untilUtc">Only lessons that start no later than this UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<TheoryLesson>> GetScheduledStartingBetweenAsync(
        DateTime afterUtc, DateTime untilUtc, CancellationToken cancellationToken = default);

    /// <summary>Gets every lesson of a group, with its marks and guests, in the order of their start.</summary>
    /// <param name="groupId">The group.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The lessons.</returns>
    Task<IReadOnlyList<TheoryLesson>> GetOfGroupAsync(Guid groupId, CancellationToken cancellationToken = default);

    /// <summary>Gets the lessons not cancelled of some groups that start after a moment, in the order of their start.</summary>
    /// <param name="groupIds">The groups.</param>
    /// <param name="afterUtc">The moment.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The lessons, with their marks and guests.</returns>
    Task<IReadOnlyList<TheoryLesson>> GetUpcomingOfGroupsAsync(
        IReadOnlyCollection<Guid> groupIds, DateTime afterUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the lessons not cancelled within a period that a group, one of some instructors or one of some classrooms takes
    /// part in: what a new schedule must not overlap.
    /// </summary>
    /// <param name="period">The period.</param>
    /// <param name="groupId">The group.</param>
    /// <param name="instructorIds">The instructors.</param>
    /// <param name="classroomIds">The classrooms.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The lessons.</returns>
    Task<IReadOnlyList<TheoryLesson>> GetBusyAsync(
        TimeInterval period,
        Guid groupId,
        IReadOnlyCollection<Guid> instructorIds,
        IReadOnlyCollection<Guid> classroomIds,
        CancellationToken cancellationToken = default);

    /// <summary>Tells whether a classroom has a lesson not cancelled that overlaps a time.</summary>
    /// <param name="classroomId">The classroom.</param>
    /// <param name="time">The time.</param>
    /// <param name="exceptLessonId">The lesson to leave out, such as the one being moved.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> if the classroom is busy.</returns>
    Task<bool> HasClassroomOverlapAsync(
        Guid classroomId, TimeInterval time, Guid? exceptLessonId = null, CancellationToken cancellationToken = default);

    /// <summary>Deletes a lesson that a new schedule replaces.</summary>
    /// <param name="lesson">The lesson, which no attendance is marked for.</param>
    void Remove(TheoryLesson lesson);

    /// <summary>Gets every lesson of some groups, with its marks and guests, in the order of their start.</summary>
    /// <param name="groupIds">The groups.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The lessons.</returns>
    Task<IReadOnlyList<TheoryLesson>> GetOfGroupsAsync(IReadOnlyCollection<Guid> groupIds, CancellationToken cancellationToken = default);

    /// <summary>Gets the lessons some contracts come to as guests, with their marks and guests.</summary>
    /// <param name="contractIds">The contracts.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The lessons.</returns>
    Task<IReadOnlyList<TheoryLesson>> GetWithGuestsAsync(IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken = default);
}
