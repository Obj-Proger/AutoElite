using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Policies;

/// <summary>A driving lesson the student has, as the limits count it.</summary>
/// <param name="Day">The local day of the lesson.</param>
/// <param name="Hours">The length of the lesson in hours.</param>
/// <param name="IsAhead">Whether the lesson is booked and has not started.</param>
public sealed record CountedLesson(DateOnly Day, decimal Hours, bool IsAhead);

/// <summary>What the rules of booking look at when a student wants a window.</summary>
/// <param name="Today">The local day now.</param>
/// <param name="Lessons">The lessons the student has, driven and booked.</param>
/// <param name="Hours">The driving hours of the contract.</param>
/// <param name="PaidShare">The share of the contract that is paid, from 0 to 1.</param>
/// <param name="HasOverdueDebt">Whether a payment of the contract is overdue.</param>
/// <param name="OwnInstructorId">The student's own instructor, if they have one.</param>
/// <param name="OwnInstructorIsFull">
/// Whether the own instructor has no free window for the next <see cref="PracticeRules.OwnInstructorDays"/> days.
/// </param>
public sealed record StudentBookingState(
    DateOnly Today,
    IReadOnlyList<CountedLesson> Lessons,
    PracticeHours Hours,
    decimal PaidShare,
    bool HasOverdueDebt,
    Guid? OwnInstructorId,
    bool OwnInstructorIsFull)
{
    /// <summary>Gets how many lessons the student has ahead.</summary>
    public int ActiveBookings => Lessons.Count(lesson => lesson.IsAhead);

    /// <summary>Counts the hours of the student's lessons in the week of a day, from Monday.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The hours.</returns>
    public decimal HoursInWeekOf(DateOnly day)
    {
        var monday = DrivingBookingPolicy.MondayOf(day);

        return Lessons.Where(lesson => lesson.Day >= monday && lesson.Day < monday.AddDays(7)).Sum(lesson => lesson.Hours);
    }
}

/// <summary>
/// Decides whether a student may book a driving window by the rules of the school. The rules are for students: staff
/// may book for a student beyond them.
/// </summary>
public static class DrivingBookingPolicy
{
    /// <summary>Checks a window against the rules.</summary>
    /// <param name="rules">The rules of the school.</param>
    /// <param name="state">The student's lessons, hours and payments.</param>
    /// <param name="instructorId">The instructor of the window.</param>
    /// <param name="day">The local day of the window.</param>
    /// <param name="hours">The length of the window in hours.</param>
    /// <returns>Success, or the first rule the booking would break.</returns>
    public static Result Check(PracticeRules rules, StudentBookingState state, Guid instructorId, DateOnly day, decimal hours)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(state);

        var general = CheckStudent(rules, state);
        if (general.IsFailure)
            return general;

        if (day > state.Today.AddDays(rules.BookingHorizonDays))
            return Result.Failure(DomainErrors.DrivingSlot.BookingNotOpenYet);

        var instructor = CheckInstructor(rules, state, instructorId);
        if (instructor.IsFailure)
            return instructor;

        if (state.Lessons.Where(lesson => lesson.Day == day).Sum(lesson => lesson.Hours) + hours > rules.MaxHoursPerDay)
            return Result.Failure(DomainErrors.DrivingSlot.DayLimitReached);

        if (state.HoursInWeekOf(day) + hours > rules.MaxHoursPerWeek)
            return Result.Failure(DomainErrors.DrivingSlot.WeekLimitReached);

        if (hours > state.Hours.Left)
            return Result.Failure(DomainErrors.DrivingSlot.NoHoursLeft);

        if (rules.OnlyPaidHours && state.Hours.Spent + hours > state.Hours.Planned * Math.Clamp(state.PaidShare, 0m, 1m))
            return Result.Failure(DomainErrors.DrivingSlot.HoursNotPaid);

        return Result.Success();
    }

    /// <summary>Checks what does not depend on the window: the number of lessons ahead and the debt.</summary>
    /// <param name="rules">The rules of the school.</param>
    /// <param name="state">The student's lessons, hours and payments.</param>
    /// <returns>Success, or the rule that keeps the student from booking anything.</returns>
    public static Result CheckStudent(PracticeRules rules, StudentBookingState state)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(state);

        if (rules.BlockOnOverdueDebt && state.HasOverdueDebt)
            return Result.Failure(DomainErrors.DrivingSlot.OverdueDebt);

        if (state.ActiveBookings >= rules.MaxActiveBookings)
            return Result.Failure(DomainErrors.DrivingSlot.TooManyActiveBookings);

        return state.Hours.Left <= 0m ? Result.Failure(DomainErrors.DrivingSlot.NoHoursLeft) : Result.Success();
    }

    /// <summary>Checks whether the student may book the windows of an instructor.</summary>
    /// <param name="rules">The rules of the school.</param>
    /// <param name="state">The student's own instructor and whether they have free windows.</param>
    /// <param name="instructorId">The instructor of the window.</param>
    /// <returns>Success, or the failure that names what is allowed instead.</returns>
    public static Result CheckInstructor(PracticeRules rules, StudentBookingState state, Guid instructorId)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(state);

        if (state.OwnInstructorId == instructorId || rules.InstructorChoice == InstructorChoice.OwnFirst)
            return Result.Success();

        if (rules.InstructorChoice == InstructorChoice.OwnOnly)
        {
            return Result.Failure(state.OwnInstructorId is null
                ? DomainErrors.DrivingSlot.OwnInstructorNotChosen
                : DomainErrors.DrivingSlot.OwnInstructorOnly);
        }

        return state.OwnInstructorId is null || state.OwnInstructorIsFull
            ? Result.Success()
            : Result.Failure(DomainErrors.DrivingSlot.OwnInstructorHasWindows);
    }

    /// <summary>Gives the Monday of the week of a day.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The Monday.</returns>
    public static DateOnly MondayOf(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
}
