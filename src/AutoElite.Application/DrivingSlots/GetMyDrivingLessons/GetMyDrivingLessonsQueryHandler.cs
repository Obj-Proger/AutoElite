using AutoElite.Application.DrivingPractice;

namespace AutoElite.Application.DrivingSlots.GetMyDrivingLessons;

/// <summary>Checks the period and reads the caller's lessons.</summary>
internal sealed class GetMyDrivingLessonsQueryHandler(
    IDrivingSlotQueries slotQueries, IPracticeProfileRepository profileRepository, ICurrentUser currentUser)
    : IQueryHandler<GetMyDrivingLessonsQuery, IReadOnlyList<StudentDrivingLessonItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<StudentDrivingLessonItem>>> Handle(
        GetMyDrivingLessonsQuery query, CancellationToken cancellationToken)
    {
        var periodResult = SchedulePeriod.Create(query.FromUtc, query.ToUtc);
        if (periodResult.IsFailure)
            return Result.Failure<IReadOnlyList<StudentDrivingLessonItem>>(periodResult.Error);

        var studentId = currentUser.GetRequiredUserId();
        var lessons = await slotQueries.GetOfStudentAsync(studentId, periodResult.Value, cancellationToken);
        var profiles = await profileRepository.GetOfStudentAsync(studentId, cancellationToken);

        return Result.Success<IReadOnlyList<StudentDrivingLessonItem>>(
        [
            .. lessons.Select(lesson => StudentView.Of(
                lesson, profiles.FirstOrDefault(profile => profile.ContractId == lesson.Booking.ContractId)))
        ]);
    }
}
