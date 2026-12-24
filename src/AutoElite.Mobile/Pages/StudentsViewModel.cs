using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The students tab. A driving instructor sees their own students, the nearest lesson first, and those without an
/// instructor whom they fit and can take, filtered by a part of the name or the contract number; each of their own opens
/// the student as their instructor sees them. A manager or an administrator finds any student of the school by a part of the name, the email
/// address or the phone number, each opening the card with the contracts and payments. A user with both roles sees
/// both. The students of an instructor are read from the API or, without a network, from the device.
/// </summary>
public sealed class StudentsViewModel : ViewModel
{
    private readonly PracticeBook _practice;
    private readonly UserSession _session;
    private readonly TimeProvider _timeProvider;
    private IReadOnlyList<PracticeStudentItem> _mine = [];
    private IReadOnlyList<PracticeStudentItem> _free = [];

    /// <summary>Initializes a new instance of the <see cref="StudentsViewModel"/> class.</summary>
    /// <param name="search">The search of the students.</param>
    /// <param name="practice">The students of a driving instructor and those without one.</param>
    /// <param name="session">The user, whose roles choose what the tab shows.</param>
    /// <param name="timeProvider">The clock.</param>
    public StudentsViewModel(StudentSearch search, PracticeBook practice, UserSession session, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(search);
        _practice = practice;
        _session = session;
        _timeProvider = timeProvider;
        Search = search;
        Search.Chosen = OpenCardAsync;
        RefreshCommand = new Command(async () => await RefreshAsync());
        MineCommand = new Command(() => ShowsFree = false);
        FreeCommand = new Command(() => ShowsFree = true);
    }

    /// <summary>Gets the search of the students.</summary>
    public StudentSearch Search { get; }

    /// <summary>Gets a value indicating whether the user is a driving instructor, who sees their students.</summary>
    public bool IsDriver
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the user works in the office, who finds any student.</summary>
    public bool IsOffice
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the user has both roles, and both parts get their headings.</summary>
    public bool HasBoth => IsDriver && IsOffice;

    /// <summary>Gets or sets a part of the name that filters the students of the instructor.</summary>
    public string Filter
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                ShowStudents();
        }
    } = string.Empty;

    /// <summary>Gets the students of the instructor that the filter keeps.</summary>
    public IReadOnlyList<LessonRow> Students
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets the students without an instructor that the filter keeps.</summary>
    public IReadOnlyList<FreeStudentEntry> FreeStudents
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets a value indicating whether the students without an instructor are shown.</summary>
    public bool ShowsFree
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(ShowsMine));
            ShowStudents();
        }
    }

    /// <summary>Gets a value indicating whether the own students of the instructor are shown.</summary>
    public bool ShowsMine => !ShowsFree;

    /// <summary>Gets the caption of the own students, with their number.</summary>
    public string MineCaption
    {
        get;
        private set => SetProperty(ref field, value);
    } = AppTexts.Get("MyStudents.Mine");

    /// <summary>Gets the caption of the students without an instructor, with their number.</summary>
    public string FreeCaption
    {
        get;
        private set => SetProperty(ref field, value);
    } = AppTexts.Get("MyStudents.Free");

    /// <summary>Gets the command that shows the own students.</summary>
    public Command MineCommand { get; }

    /// <summary>Gets the command that shows the students without an instructor.</summary>
    public Command FreeCommand { get; }

    /// <summary>Gets what the list of the instructor says when it is empty, or <see langword="null"/>.</summary>
    public string? EmptyText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets that the students are from the device, or why they could not be read.</summary>
    public string? Notice
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether the page is pulled down to read the students again.</summary>
    public bool IsRefreshing
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that reads the students again.</summary>
    public Command RefreshCommand { get; }

    /// <summary>Shows what the roles of the user call for: their students, the search, or both.</summary>
    /// <returns>A task that completes when they are shown.</returns>
    public async Task LoadAsync()
    {
        try
        {
            var profile = (await _session.GetProfileAsync(CancellationToken.None)).Value;
            var roles = profile.Roles ?? [];
            IsDriver = roles.Contains(UserRole.DrivingInstructor);
            IsOffice = roles.Contains(UserRole.Manager) || roles.Contains(UserRole.Administrator);
            OnPropertyChanged(nameof(HasBoth));
            if (IsDriver)
                await ReadStudentsAsync();

            if (IsOffice)
                await Search.SearchNowAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private static Task OpenCardAsync(Guid studentId, string name) =>
        Routes.OpenAsync(
            Routes.ManagedStudent,
            new Dictionary<string, object> { [ManagedStudentViewModel.StudentParameter] = new StudentRequest(studentId, name) });

    private static Task OpenStudentAsync(PracticeStudentItem student) =>
        Routes.OpenAsync(
            Routes.Student,
            new Dictionary<string, object>
            {
                [StudentViewModel.StudentParameter] = new StudentRequest(student.StudentId ?? Guid.Empty, student.StudentName ?? string.Empty)
            });

    private async Task ReadStudentsAsync()
    {
        var mine = await _practice.ReadStudentsAsync(withoutInstructor: false, CancellationToken.None);
        var free = await _practice.ReadStudentsAsync(withoutInstructor: true, CancellationToken.None);
        _mine =
        [
            .. mine.Value.OrderBy(student => student.NextLessonUtc is null)
                .ThenBy(student => student.NextLessonUtc)
                .ThenByDescending(student => student.LastLessonUtc)
        ];
        _free = free.Value;
        MineCaption = AppTexts.Format("MyStudents.MineCount", _mine.Count);
        FreeCaption = AppTexts.Format("MyStudents.FreeCount", _free.Count);
        Notice = mine.IsFromCache
            ? AppTexts.Format("Students.Offline", mine.SavedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
            : null;
        ShowStudents();
    }

    private void ShowStudents()
    {
        var now = _timeProvider.GetUtcNow();
        var filter = Filter.Trim();
        bool Fits(PracticeStudentItem student) => filter.Length == 0
            || student.StudentName?.Contains(filter, StringComparison.CurrentCultureIgnoreCase) == true
            || student.ContractNumber?.Contains(filter, StringComparison.CurrentCultureIgnoreCase) == true;

        Students = ShowsMine ? [.. _mine.Where(Fits).Select(student => RowOf(student, now))] : [];
        FreeStudents = ShowsFree ? [.. _free.Where(Fits).Select(FreeOf)] : [];
        EmptyText = Students.Count + FreeStudents.Count > 0
            ? null
            : filter.Length > 0 ? AppTexts.Get("Students.NotFound")
            : ShowsFree ? AppTexts.Get("MyStudents.NoFree") : AppTexts.Get("MyStudents.Empty");
    }

    private static LessonRow RowOf(PracticeStudentItem student, DateTimeOffset now)
    {
        var culture = CultureInfo.CurrentCulture;
        var last = student.LastLessonUtc is { } lastStart
            ? AppTexts.Format("Students.Last", lastStart.ToLocalTime().ToString("d MMM", culture))
            : null;

        return new LessonRow
        {
            Icon = "car",
            Tone = student.NextLessonUtc is null ? StatusTone.Neutral : StatusTone.Accent,
            Title = student.StudentName ?? string.Empty,
            Subtitle = LessonTexts.DetailsOf(DrivenOf(student), last),
            Time = student.NextLessonUtc?.ToLocalTime().ToString("t", culture) ?? string.Empty,
            Day = student.NextLessonUtc is { } next ? TodayCards.DayWordOf(next, now) : AppTexts.Get("Students.NoNext"),
            Command = new Command(async () => await OpenStudentAsync(student))
        };
    }

    private static string DrivenOf(PracticeStudentItem student) => AppTexts.Format(
        "MyStudents.Hours", PracticeTexts.Number(student.DrivenHours), PracticeTexts.Number(student.PlannedHours));

    private FreeStudentEntry FreeOf(PracticeStudentItem student) => new()
    {
        Name = student.StudentName ?? string.Empty,
        PhotoId = student.StudentPhotoDocumentId,
        Details = LessonTexts.DetailsOf(
            student.Category is { } category ? CategoryNames.Of(category) : null,
            PracticeTexts.Gearbox(student.Transmission),
            DrivenOf(student)),
        TakeCommand = new Command(async () => await TakeAsync(student))
    };

    // The student taken opens at once, so that the instructor writes to them or books the first lesson.
    private async Task TakeAsync(PracticeStudentItem student)
    {
        if (student.ContractId is not { } contractId)
            return;

        try
        {
            await _practice.TakeAsync(contractId, CancellationToken.None);
            ShowsFree = false;
            await OpenStudentAsync(student);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private async Task RefreshAsync()
    {
        try
        {
            await LoadAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }
}
