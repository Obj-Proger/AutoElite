namespace AutoElite.Application.DrivingSlots;

/// <summary>Leaves out of a lesson what the student does not see: closed grades and the note for colleagues.</summary>
internal static class StudentView
{
    /// <summary>Gets the lesson as the student sees it.</summary>
    /// <param name="lesson">The lesson.</param>
    /// <param name="profile">The practice profile of the contract; without one every grade is closed.</param>
    public static StudentDrivingLessonItem Of(StudentDrivingLessonItem lesson, PracticeProfile? profile)
    {
        var grades = lesson.Booking.SkillGrades
            .Where(grade => profile is not null && profile.OpenSkillIds.Contains(grade.SkillId))
            .ToList();

        return lesson with
        {
            Booking = lesson.Booking with
            {
                SkillGrades = grades,
                AverageGrade = grades.Count == 0 ? null : Math.Round((decimal)grades.Average(grade => grade.Grade), 2),
                ColleagueNote = null,
                OdometerKm = null
            }
        };
    }
}
