using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The driving of a contract as a card: the hours driven, booked, burned and left, the own instructor, the lessons that
/// cost the student something and what the student waits for. The office changes the instructor and gives the hours of a
/// missed lesson back from here; an instructor only sees it.
/// </summary>
public sealed class PracticeCard
{
    // Older changes of the instructor are of no use on the card.
    private static readonly TimeSpan _changeShown = TimeSpan.FromDays(60);

    /// <summary>Gets the own instructor, or that there is none.</summary>
    public required string Instructor { get; init; }

    /// <summary>Gets the text of the button that chooses the instructor.</summary>
    public required string InstructorAction { get; init; }

    /// <summary>Gets the command that chooses the instructor, or <see langword="null"/> when the user may not.</summary>
    public Command? InstructorCommand { get; init; }

    /// <summary>Gets a value indicating whether the user chooses the instructor.</summary>
    public bool CanChooseInstructor => InstructorCommand is not null;

    /// <summary>Gets the hours driven of those of the course.</summary>
    public required string Driven { get; init; }

    /// <summary>Gets the part of the course driven, from 0 to 1.</summary>
    public required double Progress { get; init; }

    /// <summary>Gets the hours booked, burned and left.</summary>
    public required string Hours { get; init; }

    /// <summary>Gets how much of the limits of the school the student has used.</summary>
    public required string Limits { get; init; }

    /// <summary>Gets the lessons missed or cancelled late, the latest first.</summary>
    public required IReadOnlyList<MissedLessonEntry> Missed { get; init; }

    /// <summary>Gets what the student waits for, or <see langword="null"/> when they are not on the waiting list.</summary>
    public string? Waiting { get; init; }

    /// <summary>Gets a value indicating whether the student is on the waiting list.</summary>
    public bool IsWaiting => Waiting is not null;

    /// <summary>Gets the latest change of the instructor with its reason, or <see langword="null"/>.</summary>
    public string? Change { get; init; }

    /// <summary>Gets a value indicating whether the instructor changed lately.</summary>
    public bool HasChange => Change is not null;

    /// <summary>Makes the card of a contract.</summary>
    /// <param name="practice">The practice of the contract.</param>
    /// <param name="lessons">The lessons of the contract.</param>
    /// <param name="now">The present moment.</param>
    /// <param name="chooseInstructor">Opens the choice of the instructor, or <see langword="null"/> when the user may not.</param>
    /// <param name="forgive">Gives back what a lesson cost, or <see langword="null"/> when the user may not.</param>
    /// <returns>The card.</returns>
    public static PracticeCard Of(
        ContractPractice practice,
        IReadOnlyList<StudentDrivingLessonItem> lessons,
        DateTimeOffset now,
        Command? chooseInstructor,
        Func<StudentDrivingLessonItem, Task>? forgive)
    {
        ArgumentNullException.ThrowIfNull(practice);
        ArgumentNullException.ThrowIfNull(lessons);
        var (planned, driven) = (practice.Hours?.Planned ?? 0, practice.Hours?.Driven ?? 0);

        return new PracticeCard
        {
            Instructor = practice.OwnInstructor?.Name is { Length: > 0 } name
                ? AppTexts.Format("Practice.Instructor", PracticeTexts.ShortName(name))
                : AppTexts.Get("Practice.NoInstructor"),
            InstructorAction = practice.OwnInstructor is null ? AppTexts.Get("OwnInstructor.Choose") : AppTexts.Get("OwnInstructor.Change"),
            InstructorCommand = chooseInstructor,
            Driven = AppTexts.Format("Practice.DrivenOf", PracticeTexts.Number(driven), PracticeTexts.Number(planned)),
            Progress = planned > 0 ? Math.Clamp(driven / planned, 0, 1) : 0,
            Hours = LessonTexts.DetailsOf(
                practice.Hours?.Booked is > 0 and var booked ? AppTexts.Format("Practice.BookedHours", PracticeTexts.Number(booked)) : null,
                practice.Hours?.Burned is > 0 and var burned ? AppTexts.Format("Missed.Burned", PracticeTexts.Number(burned)) : null,
                AppTexts.Format("Practice.LeftHours", PracticeTexts.Number(practice.Hours?.Left))),
            Limits = AppTexts.Format(
                "Practice.Limits",
                practice.ActiveBookings ?? 0,
                practice.MaxActiveBookings ?? 0,
                PracticeTexts.Number(practice.HoursThisWeek),
                practice.MaxHoursPerWeek ?? 0),
            Missed =
            [
                .. lessons.Where(lesson => lesson.Booking is { } booking
                        && (booking.Status == DrivingBookingStatus.NoShow || booking.IsLateCancellation == true))
                    .OrderByDescending(lesson => lesson.Slot?.StartUtc)
                    .Select(lesson => MissedOf(lesson, forgive))
            ],
            Waiting = practice.Waiting is { } waiting
                ? LessonTexts.DetailsOf(PracticeTexts.WaitingFor(waiting), waiting.Offer is null ? null : AppTexts.Get("Waiting.Offered"))
                : null,
            Change = ChangeOf(practice, now)
        };
    }

    // The first instructor of the student is no change worth telling of.
    private static string? ChangeOf(ContractPractice practice, DateTimeOffset now) =>
        practice.InstructorChanges is { Count: > 1 } changes && changes[0] is { } change && change.ChangedAtUtc > now - _changeShown
            ? LessonTexts.DetailsOf(
                change.InstructorName is { Length: > 0 } name
                    ? AppTexts.Format("OwnInstructor.Changed", PracticeTexts.ShortName(name))
                    : AppTexts.Get("OwnInstructor.Released"),
                change.ChangedAtUtc?.ToLocalTime().ToString("d MMM", CultureInfo.CurrentCulture),
                change.Reason)
            : null;

    private static MissedLessonEntry MissedOf(StudentDrivingLessonItem lesson, Func<StudentDrivingLessonItem, Task>? forgive)
    {
        var booking = lesson.Booking!;

        return new MissedLessonEntry
        {
            Title = LessonTexts.DetailsOf(
                lesson.Slot?.StartUtc?.ToLocalTime().ToString("ddd d MMMM", CultureInfo.CurrentCulture),
                booking.Status == DrivingBookingStatus.NoShow ? AppTexts.Get("Lesson.StudentNoShow") : AppTexts.Get("Missed.LateCancellation")),
            Details = LessonTexts.DetailsOf(
                booking.CancellationReason,
                PracticeTexts.ConsequenceOf(booking) ?? AppTexts.Get("Missed.NoConsequences"),
                booking.ForgivenessReason),
            ForgiveText = booking.BurnedHours is > 0 ? AppTexts.Get("Missed.ForgiveHours") : AppTexts.Get("Missed.ForgiveService"),
            ForgiveCommand = forgive is not null && PracticeTexts.CanForgive(booking) ? new Command(async () => await forgive(lesson)) : null
        };
    }
}

/// <summary>A lesson missed or cancelled late, with what it cost and giving it back.</summary>
public sealed class MissedLessonEntry
{
    /// <summary>Gets the day of the lesson and what happened.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the reason and what it cost.</summary>
    public required string Details { get; init; }

    /// <summary>Gets the text of the button that gives the cost back.</summary>
    public required string ForgiveText { get; init; }

    /// <summary>Gets the command that gives the cost back, or <see langword="null"/>.</summary>
    public Command? ForgiveCommand { get; init; }

    /// <summary>Gets a value indicating whether the cost can be given back.</summary>
    public bool CanForgive => ForgiveCommand is not null;
}
