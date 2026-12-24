using System.Globalization;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// Completing a driving lesson that has started: the hours it lasted, offered as its planned length, the grades of the
/// skills of the school and which of them the student sees, a note for the student and one for colleagues, and the
/// mileage. The skills are those last read for the contract, and the completion goes through the offline queue, so it
/// can be made right after the lesson without a network.
/// </summary>
public sealed class CompletionViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The navigation parameter that carries the <see cref="CompletionRequest"/>.</summary>
    public const string RequestParameter = "request";

    private const decimal MinHours = 0.25m;
    private const decimal MaxHours = 12m;
    private const decimal HoursStep = 0.5m;

    // The skills shown before the rest are asked for, which fits the screen of a phone.
    private const int FirstSkills = 4;

    private readonly OfflineSynchronizer _synchronizer;
    private readonly PracticeBook _practice;
    private CompletionRequest? _request;
    private decimal _hours;
    private List<SkillGradeEntry> _skills = [];
    private HashSet<Guid> _opened = [];

    /// <summary>Initializes a new instance of the <see cref="CompletionViewModel"/> class.</summary>
    /// <param name="synchronizer">Sends the completion.</param>
    /// <param name="practice">The skills and the earlier lessons of the contract.</param>
    public CompletionViewModel(OfflineSynchronizer synchronizer, PracticeBook practice)
    {
        _synchronizer = synchronizer;
        _practice = practice;
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy);
        LessCommand = new Command(() => ChangeHours(-HoursStep), () => _hours > MinHours);
        MoreCommand = new Command(() => ChangeHours(HoursStep), () => _hours < MaxHours);
        ShowAllCommand = new Command(() => ShowSkills(all: true));
    }

    /// <summary>Gets the student of the lesson.</summary>
    public string Student
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the profile photo of the student, if any.</summary>
    public Guid? PhotoId
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the day and the time of the lesson.</summary>
    public string Time
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the hours the lesson lasted.</summary>
    public string Hours
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the skills to grade that are shown.</summary>
    public IReadOnlyList<SkillGradeEntry> Skills
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasSkills));
        }
    } = [];

    /// <summary>Gets a value indicating whether the school has skills to grade.</summary>
    public bool HasSkills => Skills.Count > 0;

    /// <summary>Gets the text that shows the rest of the skills, or <see langword="null"/> when all are shown.</summary>
    public string? MoreSkills
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasMoreSkills));
        }
    }

    /// <summary>Gets a value indicating whether some skills are not shown yet.</summary>
    public bool HasMoreSkills => MoreSkills is not null;

    /// <summary>Gets why there are no skills to grade, or <see langword="null"/>.</summary>
    public string? SkillsNotice
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the note a colleague, or the instructor, left after an earlier lesson, or <see langword="null"/>.</summary>
    public string? LastNote
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets the note for the student.</summary>
    public string Note
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the note for colleagues, which the student does not see.</summary>
    public string ColleagueNote
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the mileage at the end of the lesson, as the instructor types it.</summary>
    public string Odometer
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets what is wrong with what is entered, or <see langword="null"/>.</summary>
    public string? Error
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the completion is being saved.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                SaveCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that completes the lesson.</summary>
    public Command SaveCommand { get; }

    /// <summary>Gets the command that takes half an hour off.</summary>
    public Command LessCommand { get; }

    /// <summary>Gets the command that adds half an hour.</summary>
    public Command MoreCommand { get; }

    /// <summary>Gets the command that shows all the skills.</summary>
    public Command ShowAllCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(RequestParameter, out var value) || value is not CompletionRequest request)
            return;

        _request = request;
        Student = request.Student;
        PhotoId = request.PhotoId;
        Time = request.Time;
        _hours = Math.Clamp(request.PlannedHours, MinHours, MaxHours);
        ChangeHours(0);
        _ = LoadAsync(request);
    }

    // The skills of the school with those open to the student, and the last note for colleagues.
    private async Task LoadAsync(CompletionRequest request)
    {
        if (request.ContractId is not { } contractId)
            return;

        try
        {
            var skills = (await _practice.ReadSkillsAsync(contractId, CancellationToken.None)).Value;
            _skills =
            [
                .. skills.Where(skill => skill.SkillId is not null).Select(skill => new SkillGradeEntry
                {
                    SkillId = skill.SkillId!.Value,
                    Name = skill.Name ?? string.Empty,
                    IsOpen = skill.IsOpen == true
                })
            ];
            _opened = [.. _skills.Where(skill => skill.IsOpen).Select(skill => skill.SkillId)];
            SkillsNotice = null;
            ShowSkills(all: _skills.Count <= FirstSkills + 1);

            var lessons = (await _practice.ReadLessonsAsync(contractId, CancellationToken.None)).Value;
            var last = lessons
                .Where(lesson => lesson.Booking?.Id != request.BookingId && !string.IsNullOrWhiteSpace(lesson.Booking?.ColleagueNote))
                .MaxBy(lesson => lesson.Slot?.StartUtc)?.Booking?.ColleagueNote;
            LastNote = last is null ? null : AppTexts.Format("Completion.LastNote", last);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // Never read on this device and no network: the lesson is completed without grades.
            SkillsNotice = _skills.Count == 0 ? AppTexts.Get("Completion.NoSkills") : null;
        }
    }

    private void ShowSkills(bool all)
    {
        Skills = all ? _skills : [.. _skills.Take(FirstSkills)];
        MoreSkills = all ? null : AppCounts.MoreSkills(_skills.Count - FirstSkills);
    }

    private void ChangeHours(decimal change)
    {
        _hours = Math.Clamp(_hours + change, MinHours, MaxHours);
        Hours = _hours.ToString("0.##", CultureInfo.CurrentCulture);
        LessCommand.ChangeCanExecute();
        MoreCommand.ChangeCanExecute();
    }

    private static string? Blank(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    // The mileage is left out when nothing is typed; spaces between the thousands are fine.
    private bool TryReadOdometer(out int? kilometres)
    {
        var digits = string.Concat(Odometer.Where(symbol => !char.IsWhiteSpace(symbol)));
        kilometres = int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;

        return digits.Length == 0 || kilometres is not null;
    }

    private async Task SaveAsync()
    {
        if (_request is not { } request)
            return;

        if (!TryReadOdometer(out var odometer))
        {
            Error = AppTexts.Get("Completion.InvalidOdometer");

            return;
        }

        Error = null;
        IsBusy = true;
        try
        {
            var grades = _skills.Where(skill => skill.Grade > 0)
                .Select(skill => new DrivingSkillGrade(skill.SkillId, skill.Grade))
                .ToList();

            // The access is sent only when it changed, so that another instructor's change is not undone.
            var open = _skills.Where(skill => skill.IsOpen).Select(skill => skill.SkillId).ToList();
            var result = await _synchronizer.SubmitAsync(
                new CompleteDrivingLesson(
                    request.SlotId, _hours, Blank(Note), grades, Blank(ColleagueNote), odometer, _opened.SetEquals(open) ? null : open),
                CancellationToken.None);
            var message = result switch
            {
                { Rejected: > 0 } => AppTexts.Get("Completion.Refused"),
                { IsComplete: true } => AppTexts.Get("Completion.Saved"),
                _ => AppTexts.Get("Completion.Queued")
            };
            await Shell.Current.DisplayAlertAsync(AppTexts.Get("Lesson.CompleteTitle"), message, AppTexts.Get("Common.Ok"));
            await Shell.Current.GoToAsync("..");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
