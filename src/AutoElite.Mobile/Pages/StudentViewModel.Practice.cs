using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The driving of the student for a driving instructor: the hours, every lesson of the contract with both notes, whoever
/// gave it, and the skills, of which the instructor opens to the student those they choose. The instructor takes a
/// student who has none, or gives the student up with a reason; the lessons booked stay.
/// </summary>
public sealed partial class StudentViewModel
{
    private const int MaxReasonLength = 500;

    private Guid _contractId;

    /// <summary>Gets the hours and the missed lessons of the active contract, or <see langword="null"/>.</summary>
    public PracticeCard? Practice
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasPractice));
        }
    }

    /// <summary>Gets a value indicating whether the hours of the student are shown.</summary>
    public bool HasPractice => Practice is not null;

    /// <summary>Gets the skills with their grades, each opened to the student or closed.</summary>
    public IReadOnlyList<SkillEntry> Skills
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasSkills));
        }
    } = [];

    /// <summary>Gets a value indicating whether the school grades any skills.</summary>
    public bool HasSkills => Skills.Count > 0;

    /// <summary>Gets how many of the skills the student sees.</summary>
    public string SkillsOpen
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the student is taught by the user, who can give them up.</summary>
    public bool CanRelease
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the student has no instructor and the user can take them.</summary>
    public bool CanTake
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that gives the student up.</summary>
    public Command ReleaseCommand { get; }

    /// <summary>Gets the command that takes the student.</summary>
    public Command TakeCommand { get; }

    // The driving of the active contract; without a contract, or never read on this device, only the progress is shown.
    private async Task ReadPracticeAsync(StudentProgress progress)
    {
        var profile = (await _session.GetProfileAsync(CancellationToken.None)).Value;
        if (profile.Roles?.Contains(UserRole.DrivingInstructor) != true
            || (progress.Contracts ?? []).FirstOrDefault(item => item.Status == ContractStatus.Active)?.ContractId is not { } contractId)
            return;

        _contractId = contractId;
        var practice = (await _practice.ReadAsync(contractId, CancellationToken.None)).Value;
        var lessons = (await _practice.ReadLessonsAsync(contractId, CancellationToken.None)).Value;
        Practice = PracticeCard.Of(practice, lessons, _timeProvider.GetUtcNow(), chooseInstructor: null, forgive: null);
        CanRelease = practice.OwnInstructor?.Id is { } own && own == profile.Id;
        CanTake = practice.OwnInstructor is null;
        Lessons =
        [
            .. lessons.Where(lesson => lesson.Booking is { } booking && booking.Status != DrivingBookingStatus.Cancelled)
                .OrderByDescending(lesson => lesson.Slot?.StartUtc)
                .Select(lesson => LessonOf(lesson, profile.Id))
        ];

        var skills = (await _practice.ReadSkillsAsync(contractId, CancellationToken.None)).Value;
        Skills = [.. skills.Where(skill => skill.SkillId is not null).Select(skill => SkillEntry.Of(skill, ToggleAsync))];
        CountOpen();
    }

    private StudentLessonEntry LessonOf(StudentDrivingLessonItem item, Guid? userId)
    {
        var culture = CultureInfo.CurrentCulture;
        var booking = item.Booking!;
        var outcome = booking.Status switch
        {
            DrivingBookingStatus.Completed => LessonTexts.DetailsOf(
                AppTexts.Format("Lesson.CompletedHours", PracticeTexts.Number(booking.ActualHours)),
                booking.AverageGrade is { } grade ? AppTexts.Format("Student.Grade", grade.ToString("0.0", culture)) : null),
            DrivingBookingStatus.NoShow => LessonTexts.DetailsOf(
                AppTexts.Get("Lesson.StudentNoShow"), PracticeTexts.ConsequenceOf(booking)),
            // Begun and neither completed nor marked as missed by the instructor: it waits for them, no longer coming.
            _ when item.Slot?.StartUtc <= _timeProvider.GetUtcNow() => AppTexts.Get("Student.LessonToComplete"),
            _ => AppTexts.Get("Student.LessonComing")
        };

        return new StudentLessonEntry
        {
            Time = item.Slot is { StartUtc: { } start, EndUtc: { } end } ? LessonTexts.TimeOf(start, end) : string.Empty,
            Outcome = LessonTexts.DetailsOf(
                outcome,
                item.Slot?.InstructorId == userId || item.Slot?.InstructorName is not { Length: > 0 } name
                    ? null
                    : PracticeTexts.ShortName(name)),
            Note = string.IsNullOrWhiteSpace(booking.InstructorNote) ? null : booking.InstructorNote,
            ColleagueNote = string.IsNullOrWhiteSpace(booking.ColleagueNote) ? null : booking.ColleagueNote
        };
    }

    // The skill changes at once and goes back if the API refuses.
    private async Task ToggleAsync(SkillEntry skill)
    {
        skill.IsOpen = !skill.IsOpen;
        CountOpen();
        try
        {
            await _practice.OpenSkillsAsync(
                _contractId, Skills.Where(item => item.IsOpen).Select(item => item.SkillId), CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            skill.IsOpen = !skill.IsOpen;
            CountOpen();
            Notice = ProblemTexts.Of(exception);
        }
    }

    private void CountOpen() =>
        SkillsOpen = AppTexts.Format("Skills.OpenedOf", Skills.Count(skill => skill.IsOpen), Skills.Count);

    private Task TakeAsync() => RunAsync(() => _practice.TakeAsync(_contractId, CancellationToken.None));

    private async Task ReleaseAsync()
    {
        var reason = await Shell.Current.DisplayPromptAsync(
            AppTexts.Get("MyStudents.ReleaseTitle"),
            AppTexts.Get("MyStudents.ReleaseText"),
            AppTexts.Get("MyStudents.ReleaseConfirm"),
            AppTexts.Get("Common.Cancel"),
            AppTexts.Get("CancelLesson.Reason"),
            maxLength: MaxReasonLength);
        if (reason is null)
            return;

        if (string.IsNullOrWhiteSpace(reason))
        {
            Notice = AppTexts.Get("MyStudents.MissingReason");

            return;
        }

        await RunAsync(() => _practice.ReleaseAsync(_contractId, reason.Trim(), CancellationToken.None));
    }

    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
            await LoadAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }
}
