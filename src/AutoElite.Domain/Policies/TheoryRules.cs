using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Policies;

/// <summary>The rules of the school for the theory: the length of a lesson, the ways to make up a topic, the materials.</summary>
/// <param name="AcademicHourMinutes">The length of an academic hour, in minutes.</param>
/// <param name="BreakMinutes">The break between two academic hours of a lesson, in minutes.</param>
/// <param name="JoinLeadMinutes">How many minutes before an online lesson the students may join it.</param>
/// <param name="SelfStudyCredit">Whether a student may make up a topic on their own, by its materials and its test.</param>
/// <param name="SelfStudyPassPercent">The share of right answers that passes the test of a topic, in percent.</param>
/// <param name="GroupMakeUp">Whether a student may make up a topic as a guest at a lesson of another group.</param>
/// <param name="IndividualMakeUp">Whether an instructor may mark a topic made up with the student.</param>
/// <param name="MaterialVisibility">When the students of a group see the materials of a topic.</param>
public sealed record TheoryRules(
    int AcademicHourMinutes,
    int BreakMinutes,
    int JoinLeadMinutes,
    bool SelfStudyCredit,
    int SelfStudyPassPercent,
    bool GroupMakeUp,
    bool IndividualMakeUp,
    MaterialVisibility MaterialVisibility)
{
    /// <summary>The shortest academic hour, in minutes.</summary>
    public const int MinAcademicHourMinutes = 30;

    /// <summary>The longest academic hour, in minutes.</summary>
    public const int MaxAcademicHourMinutes = 90;

    /// <summary>The longest break between academic hours, in minutes.</summary>
    public const int MaxBreakMinutes = 30;

    /// <summary>The earliest the students may join an online lesson, in minutes before it.</summary>
    public const int MaxJoinLeadMinutes = 60;

    /// <summary>The most academic hours of one lesson.</summary>
    public const int MaxLessonHours = 6;

    /// <summary>
    /// Gets the rules a new school starts with: an academic hour of 45 minutes with breaks of 10, joining 15 minutes before,
    /// every way to make up a topic with 80% for its test, and materials open after the lesson.
    /// </summary>
    public static TheoryRules Default { get; } = new(45, 10, 15, true, 80, true, true, MaterialVisibility.AfterLesson);

    /// <summary>Gets a value indicating whether a missed topic can be made up in any way.</summary>
    public bool AnyMakeUp => SelfStudyCredit || GroupMakeUp || IndividualMakeUp;

    /// <summary>Tells whether the values are in range.</summary>
    /// <returns><see langword="true"/> if every value is in range.</returns>
    public bool IsValid() =>
        AcademicHourMinutes is >= MinAcademicHourMinutes and <= MaxAcademicHourMinutes
        && BreakMinutes is >= 0 and <= MaxBreakMinutes
        && JoinLeadMinutes is >= 0 and <= MaxJoinLeadMinutes
        && SelfStudyPassPercent is >= 1 and <= 100
        && Enum.IsDefined(MaterialVisibility);

    /// <summary>Gives the length of a lesson of a number of academic hours, with the breaks between them.</summary>
    /// <param name="hours">The academic hours of the lesson, at least one.</param>
    /// <returns>The length of the lesson.</returns>
    public TimeSpan LengthOf(int hours)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(hours, 1);

        return TimeSpan.FromMinutes((hours * AcademicHourMinutes) + ((hours - 1) * BreakMinutes));
    }

    /// <summary>
    /// Gives how many academic hours fit into a lesson of a length, at least one: the number of hours whose lesson is
    /// closest to the length.
    /// </summary>
    /// <param name="length">The length of the lesson.</param>
    /// <returns>The academic hours of the lesson, from 1 to <see cref="MaxLessonHours"/>.</returns>
    public int HoursIn(TimeSpan length)
    {
        var best = 1;
        for (var hours = 2; hours <= MaxLessonHours; hours++)
        {
            if (Math.Abs((LengthOf(hours) - length).TotalMinutes) < Math.Abs((LengthOf(best) - length).TotalMinutes))
                best = hours;
        }

        return best;
    }
}
