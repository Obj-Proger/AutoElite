using AutoElite.Client.Api.Models;
using AutoElite.Web.Schedule;

namespace AutoElite.Web.Learning;

/// <summary>
/// One entry of the student's own schedule: a theory lesson of their group, a driving lesson they booked or an exam,
/// as the schedule shows it, with what the API read about it, so that its dialog needs nothing more.
/// </summary>
/// <param name="Event">The entry as the schedule shows it.</param>
/// <param name="Driving">The driving lesson, for an entry of that kind.</param>
/// <param name="Theory">The theory lesson with the attendance of the student, for an entry of that kind.</param>
/// <param name="Exam">The exam with the result of the student, for an entry of that kind.</param>
internal sealed record MyEntry(
    ScheduleEvent Event,
    StudentDrivingLessonItem? Driving = null,
    StudentTheoryLessonItem? Theory = null,
    StudentExamItem? Exam = null)
{
    /// <summary>Gets whether the student has yet to rate the driving lesson, which they do once it is completed.</summary>
    public bool AwaitsRating => Driving?.Booking is { Status: DrivingBookingStatus.Completed, StudentRating: null };
}
