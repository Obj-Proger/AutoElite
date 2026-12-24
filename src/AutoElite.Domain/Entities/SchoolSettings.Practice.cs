using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Domain.Entities;

/// <summary>The rules of the school for the driving practice: booking, missed lessons and the waiting list.</summary>
public sealed partial class SchoolSettings
{
    /// <summary>Gets how many driving lessons ahead a student may hold at a time.</summary>
    public int MaxActiveBookings { get; private set; } = PracticeRules.Default.MaxActiveBookings;

    /// <summary>Gets how many hours of driving a day a student may book.</summary>
    public int MaxDrivingHoursPerDay { get; private set; } = PracticeRules.Default.MaxHoursPerDay;

    /// <summary>Gets how many hours of driving a week a student may book.</summary>
    public int MaxDrivingHoursPerWeek { get; private set; } = PracticeRules.Default.MaxHoursPerWeek;

    /// <summary>Gets for how many days ahead the booking of driving lessons is open.</summary>
    public int BookingHorizonDays { get; private set; } = PracticeRules.Default.BookingHorizonDays;

    /// <summary>Gets a value indicating whether a student may book only the hours their payments cover.</summary>
    public bool BookOnlyPaidHours { get; private set; } = PracticeRules.Default.OnlyPaidHours;

    /// <summary>Gets a value indicating whether a student with an overdue payment may not book.</summary>
    public bool BlockBookingOnOverdueDebt { get; private set; } = PracticeRules.Default.BlockOnOverdueDebt;

    /// <summary>Gets whose windows a student may book.</summary>
    public InstructorChoice InstructorChoice { get; private set; } = PracticeRules.Default.InstructorChoice;

    /// <summary>Gets a value indicating whether a student may change their own instructor without a manager.</summary>
    public bool StudentChangesInstructor { get; private set; } = PracticeRules.Default.StudentChangesInstructor;

    /// <summary>Gets what follows a late cancellation or a no-show.</summary>
    public MissedLessonConsequence MissedLessonConsequence { get; private set; } = PracticeRules.Default.MissedLesson;

    /// <summary>Gets the service added to the contract for a missed lesson, if the school charges one.</summary>
    public Guid? MissedLessonServiceId { get; private set; }

    /// <summary>Gets a value indicating whether students may wait for a driving window in a list.</summary>
    public bool WaitingListEnabled { get; private set; } = PracticeRules.Default.WaitingList;

    /// <summary>Gets for how many minutes a window is held for the student it is offered to.</summary>
    public int WaitingListHoldMinutes { get; private set; } = PracticeRules.Default.HoldMinutes;

    /// <summary>Gets with how few hours before the start a window is offered to everyone waiting at once.</summary>
    public int WaitingListOpenToAllHours { get; private set; } = PracticeRules.Default.OpenToAllHours;

    /// <summary>Gets the rules of the driving practice as one value.</summary>
    public PracticeRules PracticeRules => new(
        MaxActiveBookings,
        MaxDrivingHoursPerDay,
        MaxDrivingHoursPerWeek,
        BookingHorizonDays,
        BookOnlyPaidHours,
        BlockBookingOnOverdueDebt,
        InstructorChoice,
        StudentChangesInstructor,
        MissedLessonConsequence,
        MissedLessonServiceId,
        WaitingListEnabled,
        WaitingListHoldMinutes,
        WaitingListOpenToAllHours);

    /// <summary>Replaces the rules of the driving practice.</summary>
    /// <param name="rules">The new rules; the service is kept only when missed lessons are charged.</param>
    /// <returns>A failure if a value is out of range or missed lessons are charged without a service.</returns>
    public Result UpdatePracticeRules(PracticeRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        if (!rules.IsValid())
            return Result.Failure(DomainErrors.SchoolSettings.PracticeRulesOutOfRange);

        var charged = rules.MissedLesson == MissedLessonConsequence.ChargeService;
        if (charged && (rules.MissedLessonServiceId ?? Guid.Empty) == Guid.Empty)
            return Result.Failure(DomainErrors.SchoolSettings.MissedLessonServiceRequired);

        MaxActiveBookings = rules.MaxActiveBookings;
        MaxDrivingHoursPerDay = rules.MaxHoursPerDay;
        MaxDrivingHoursPerWeek = rules.MaxHoursPerWeek;
        BookingHorizonDays = rules.BookingHorizonDays;
        BookOnlyPaidHours = rules.OnlyPaidHours;
        BlockBookingOnOverdueDebt = rules.BlockOnOverdueDebt;
        InstructorChoice = rules.InstructorChoice;
        StudentChangesInstructor = rules.StudentChangesInstructor;
        MissedLessonConsequence = rules.MissedLesson;
        MissedLessonServiceId = charged ? rules.MissedLessonServiceId : null;
        WaitingListEnabled = rules.WaitingList;
        WaitingListHoldMinutes = rules.HoldMinutes;
        WaitingListOpenToAllHours = rules.OpenToAllHours;

        return Result.Success();
    }
}
