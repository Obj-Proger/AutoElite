using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Policies;

/// <summary>The rules of the school for the driving practice: booking, missed lessons and the waiting list.</summary>
/// <param name="MaxActiveBookings">How many lessons ahead a student may hold at a time.</param>
/// <param name="MaxHoursPerDay">How many hours a day a student may book.</param>
/// <param name="MaxHoursPerWeek">How many hours a week, from Monday, a student may book.</param>
/// <param name="BookingHorizonDays">For how many days ahead booking is open.</param>
/// <param name="OnlyPaidHours">Whether a student may book only the hours their payments cover.</param>
/// <param name="BlockOnOverdueDebt">Whether a student with an overdue payment may not book.</param>
/// <param name="InstructorChoice">Whose windows a student may book.</param>
/// <param name="StudentChangesInstructor">Whether a student may change their own instructor without a manager.</param>
/// <param name="MissedLesson">What follows a late cancellation or a no-show.</param>
/// <param name="MissedLessonServiceId">The service added for <see cref="MissedLessonConsequence.ChargeService"/>.</param>
/// <param name="WaitingList">Whether students may wait for a window in a list.</param>
/// <param name="HoldMinutes">For how many minutes a window is held for the student it is offered to.</param>
/// <param name="OpenToAllHours">With fewer hours than this before the start, a window is offered to everyone waiting at once.</param>
public sealed record PracticeRules(
    int MaxActiveBookings,
    int MaxHoursPerDay,
    int MaxHoursPerWeek,
    int BookingHorizonDays,
    bool OnlyPaidHours,
    bool BlockOnOverdueDebt,
    InstructorChoice InstructorChoice,
    bool StudentChangesInstructor,
    MissedLessonConsequence MissedLesson,
    Guid? MissedLessonServiceId,
    bool WaitingList,
    int HoldMinutes,
    int OpenToAllHours)
{
    /// <summary>The most lessons ahead the school may allow.</summary>
    public const int MaxMaxActiveBookings = 20;

    /// <summary>The most hours a day the school may allow.</summary>
    public const int MaxMaxHoursPerDay = 12;

    /// <summary>The most hours a week the school may allow.</summary>
    public const int MaxMaxHoursPerWeek = 60;

    /// <summary>The longest time ahead booking may be open for, in days.</summary>
    public const int MaxBookingHorizonDays = 90;

    /// <summary>The shortest time a window may be held for, in minutes.</summary>
    public const int MinHoldMinutes = 5;

    /// <summary>The longest time a window may be held for, in minutes.</summary>
    public const int MaxHoldMinutes = 240;

    /// <summary>The longest time before the start at which a window may be opened to everyone, in hours.</summary>
    public const int MaxOpenToAllHours = 48;

    /// <summary>For how many days <see cref="InstructorChoice.OwnUnlessFull"/> looks for windows of the own instructor.</summary>
    public const int OwnInstructorDays = 7;

    /// <summary>Gets the rules a school starts with.</summary>
    public static PracticeRules Default { get; } = new(
        2, 3, 6, 14, false, false, InstructorChoice.OwnFirst, true, MissedLessonConsequence.BurnHours, null, true, 30, 3);

    /// <summary>Tells whether every rule is within its range.</summary>
    /// <returns><see langword="true"/> if the rules may be kept.</returns>
    public bool IsValid() =>
        MaxActiveBookings is >= 1 and <= MaxMaxActiveBookings
        && MaxHoursPerDay is >= 1 and <= MaxMaxHoursPerDay
        && MaxHoursPerWeek is >= 1 and <= MaxMaxHoursPerWeek
        && MaxHoursPerWeek >= MaxHoursPerDay
        && BookingHorizonDays is >= 1 and <= MaxBookingHorizonDays
        && Enum.IsDefined(InstructorChoice)
        && Enum.IsDefined(MissedLesson)
        && HoldMinutes is >= MinHoldMinutes and <= MaxHoldMinutes
        && OpenToAllHours is >= 0 and <= MaxOpenToAllHours;
}
