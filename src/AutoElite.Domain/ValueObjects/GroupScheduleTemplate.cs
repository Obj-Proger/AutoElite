using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Domain.ValueObjects;

/// <summary>
/// How a group meets: on which days of the week, from what time, for how many academic hours, and where. The schedule of
/// the group is laid out by it, and a lesson added at the end after a cancellation follows it.
/// </summary>
public sealed class GroupScheduleTemplate : ValueObject
{
    /// <summary>Gets the days of the week as bits: 1 for Sunday, 2 for Monday and so on, as <see cref="DayOfWeek"/>.</summary>
    public int DayMask { get; private set; }

    /// <summary>Gets the local time the lessons start, in the time zone of the branch.</summary>
    public TimeOnly StartTime { get; private set; }

    /// <summary>Gets the academic hours of a lesson.</summary>
    public int AcademicHours { get; private set; }

    /// <summary>Gets how the lessons are held.</summary>
    public LessonFormat Format { get; private set; }

    /// <summary>Gets the classroom of the lessons in person, if chosen.</summary>
    public Guid? ClassroomId { get; private set; }

    /// <summary>Gets the days of the week, from Monday.</summary>
    public IReadOnlyList<DayOfWeek> Days =>
    [
        .. Enum.GetValues<DayOfWeek>()
            .Where(day => (DayMask & (1 << (int)day)) != 0)
            .OrderBy(day => ((int)day + 6) % 7)
    ];

    private GroupScheduleTemplate(int dayMask, TimeOnly startTime, int academicHours, LessonFormat format, Guid? classroomId)
    {
        DayMask = dayMask;
        StartTime = startTime;
        AcademicHours = academicHours;
        Format = format;
        ClassroomId = classroomId;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private GroupScheduleTemplate()
    {
    }

    /// <summary>Creates a template.</summary>
    /// <param name="days">The days of the week; at least one.</param>
    /// <param name="startTime">The local time the lessons start.</param>
    /// <param name="academicHours">The academic hours of a lesson, from 1 to <see cref="TheoryRules.MaxLessonHours"/>.</param>
    /// <param name="format">How the lessons are held.</param>
    /// <param name="classroomId">The classroom of lessons in person, if chosen.</param>
    /// <returns>The template, or a failure if a value is not valid.</returns>
    public static Result<GroupScheduleTemplate> Create(
        IReadOnlyCollection<DayOfWeek> days, TimeOnly startTime, int academicHours, LessonFormat format, Guid? classroomId)
    {
        ArgumentNullException.ThrowIfNull(days);

        if (days.Count == 0 || days.Any(day => !Enum.IsDefined(day)))
            return Result.Failure<GroupScheduleTemplate>(DomainErrors.StudyGroup.TemplateDaysEmpty);

        if (academicHours is < 1 or > TheoryRules.MaxLessonHours)
            return Result.Failure<GroupScheduleTemplate>(DomainErrors.StudyGroup.TemplateHoursOutOfRange);

        var settingResult = new LessonSetting(format, classroomId).Validate();
        if (settingResult.IsFailure)
            return Result.Failure<GroupScheduleTemplate>(settingResult.Error);

        var mask = days.Aggregate(0, (bits, day) => bits | (1 << (int)day));

        return new GroupScheduleTemplate(mask, startTime, academicHours, format, settingResult.Value.ClassroomId);
    }

    /// <summary>Tells whether the group meets on a day of the week.</summary>
    /// <param name="day">The day of the week.</param>
    /// <returns><see langword="true"/> if the group meets on the day.</returns>
    public bool Includes(DayOfWeek day) => (DayMask & (1 << (int)day)) != 0;

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return DayMask;
        yield return StartTime;
        yield return AcademicHours;
        yield return Format;
        yield return ClassroomId;
    }
}
