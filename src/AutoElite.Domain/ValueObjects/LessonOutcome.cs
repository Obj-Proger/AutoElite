namespace AutoElite.Domain.ValueObjects;

/// <summary>What the instructor records when a driving lesson is over.</summary>
/// <param name="ActualHours">The actual length of the lesson; the contract checks the range.</param>
/// <param name="SkillGrades">The grades per skill, at most one per skill; may be empty.</param>
/// <param name="StudentNote">A note the student reads, if any.</param>
/// <param name="ColleagueNote">A note only instructors and staff read, if any.</param>
/// <param name="OdometerKm">The odometer of the vehicle at the end of the lesson, if written down.</param>
public sealed record LessonOutcome(
    decimal ActualHours,
    IReadOnlyCollection<SkillGrade> SkillGrades,
    string? StudentNote = null,
    string? ColleagueNote = null,
    int? OdometerKm = null)
{
    /// <summary>The highest reading of an odometer.</summary>
    public const int MaxOdometerKm = 9_999_999;
}
