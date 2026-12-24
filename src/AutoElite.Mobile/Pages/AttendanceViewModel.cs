using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The attendance at a theory lesson that has started: the students expected at it, guests from other groups included,
/// each present unless marked absent before, and saving the marks of the whole group at once; an online lesson opens its
/// video call, and a student of another group can be added as a guest. The marks go through the offline queue, so they can be
/// taken in a classroom without a network.
/// </summary>
public sealed class AttendanceViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The query parameter of the route that names the lesson.</summary>
    public const string LessonParameter = "lessonId";

    private readonly InstructorSchedule _schedule;
    private readonly OfflineSynchronizer _synchronizer;
    private readonly TheoryOffice _office;
    private Guid _lessonId;
    private Uri? _videoLink;

    /// <summary>Initializes a new instance of the <see cref="AttendanceViewModel"/> class.</summary>
    /// <param name="schedule">The lessons of the instructor.</param>
    /// <param name="synchronizer">Sends the marks.</param>
    /// <param name="office">Adds a student of another group as a guest.</param>
    public AttendanceViewModel(InstructorSchedule schedule, OfflineSynchronizer synchronizer, TheoryOffice office)
    {
        _schedule = schedule;
        _synchronizer = synchronizer;
        _office = office;
        SaveCommand = new Command(async () => await SaveAsync(), () => Students.Count > 0 && !IsBusy);
        OpenVideoCommand = new Command(async () => await OpenVideoAsync());
        AddGuestCommand = new Command(async () => await AddGuestAsync(), () => !IsBusy);
    }

    /// <summary>Gets the topic of the lesson.</summary>
    public string Topic
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the day, the time and the group of the lesson.</summary>
    public string Details
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the students expected at the lesson.</summary>
    public IReadOnlyList<AttendanceEntry> Students
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                SaveCommand.ChangeCanExecute();
        }
    } = [];

    /// <summary>Gets that the lesson is from the device or could not be read, or <see langword="null"/>.</summary>
    public string? Notice
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNotice));
        }
    }

    /// <summary>Gets a value indicating whether there is a notice to show.</summary>
    public bool HasNotice => Notice is not null;

    /// <summary>Gets a value indicating whether the marks are being saved.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                SaveCommand.ChangeCanExecute();
                AddGuestCommand.ChangeCanExecute();
            }
        }
    }

    /// <summary>Gets how many of the students are marked present, such as «17 из 19».</summary>
    public string Present
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the lesson is online, with a link to open.</summary>
    public bool IsOnline
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that saves the marks of every student shown.</summary>
    public Command SaveCommand { get; }

    /// <summary>Gets the command that opens the video call of an online lesson.</summary>
    public Command OpenVideoCommand { get; }

    /// <summary>Gets the command that adds a student of another group as a guest.</summary>
    public Command AddGuestCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(LessonParameter, out var value) && Guid.TryParse(value?.ToString(), out var lessonId))
            _lessonId = lessonId;
    }

    /// <summary>Reads the lesson and its students.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        Cached<TheoryLessonDetails> lesson;
        try
        {
            lesson = await _schedule.ReadTheoryLessonAsync(_lessonId, CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Students = [];
            Notice = AppTexts.Get("Attendance.Unavailable");

            return;
        }

        var details = lesson.Value;
        Topic = details.Parts is { Count: > 0 } parts ? TheoryTexts.Parts(parts) : details.TopicTitle ?? string.Empty;
        var online = details.Format == LessonFormat.Online;
        _videoLink = online && Uri.TryCreate(details.LessonVideoLink ?? details.VideoLink, UriKind.Absolute, out var link) ? link : null;
        IsOnline = _videoLink is not null;
        Details = LessonTexts.DetailsOf(
            details is { StartUtc: { } start, EndUtc: { } end } ? LessonTexts.TimeOf(start, end) : null,
            details.GroupName,
            online ? AppTexts.Get("MyTheory.Online") : details.ClassroomName);
        Students =
        [
            .. (details.Participants ?? [])
                .Where(participant => participant.ContractId is not null)
                .Select(participant => new AttendanceEntry
                {
                    ContractId = participant.ContractId!.Value,
                    Name = participant.StudentName ?? string.Empty,
                    Contract = participant.IsGuest == true
                        ? LessonTexts.DetailsOf(AppTexts.Get("Attendance.Guest"), participant.ContractNumber)
                        : participant.ContractNumber ?? string.Empty,
                    PhotoId = participant.StudentPhotoDocumentId,
                    IsPresent = participant.IsPresent ?? true
                })
        ];
        foreach (var student in Students)
            student.PropertyChanged += (_, _) => CountPresent();

        CountPresent();
        Notice = lesson.IsFromCache ? AppTexts.Get("Attendance.Offline") : null;
    }

    private void CountPresent() =>
        Present = AppTexts.Format("Attendance.PresentOf", Students.Count(student => student.IsPresent), Students.Count);

    private async Task OpenVideoAsync()
    {
        if (_videoLink is { } link)
            await Browser.Default.OpenAsync(link, BrowserLaunchMode.External);
    }

    // The students of the other groups of the course, those who missed a topic of the lesson first; the one chosen is added
    // and the list is read again. It needs the network.
    private async Task AddGuestAsync()
    {
        IsBusy = true;
        try
        {
            var candidates = await _office.ReadGuestCandidatesAsync(_lessonId, CancellationToken.None);
            if (candidates.Count == 0)
            {
                await Shell.Current.DisplayAlertAsync(
                    AppTexts.Get("Attendance.AddGuest"), AppTexts.Get("Attendance.NoCandidates"), AppTexts.Get("Common.Ok"));

                return;
            }

            var labels = candidates
                .Select(candidate => LessonTexts.DetailsOf(
                    candidate.StudentName,
                    candidate.GroupName,
                    candidate.MissedTopics is { Count: > 0 } missed ? AppTexts.Format("Attendance.Missed", string.Join(", ", missed)) : null))
                .ToArray();
            var chosen = await Shell.Current.DisplayActionSheetAsync(
                AppTexts.Get("Attendance.AddGuest"), AppTexts.Get("Common.Cancel"), null, labels);
            var index = Array.IndexOf(labels, chosen);
            if (index < 0 || candidates[index].ContractId is not { } contractId)
                return;

            await _office.AddGuestAsync(_lessonId, contractId, CancellationToken.None);
            await LoadAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SaveAsync()
    {
        IsBusy = true;
        try
        {
            var marks = Students.Select(student => new TheoryAttendanceMark(student.ContractId, student.IsPresent)).ToList();
            var result = await _synchronizer.SubmitAsync(new MarkTheoryAttendance(_lessonId, marks), CancellationToken.None);
            var message = result switch
            {
                { Rejected: > 0 } => AppTexts.Get("Attendance.Refused"),
                { IsComplete: true } => AppTexts.Get("Attendance.Saved"),
                _ => AppTexts.Get("Attendance.Queued")
            };
            await Shell.Current.DisplayAlertAsync(AppTexts.Get("Attendance.Title"), message, AppTexts.Get("Common.Ok"));
            await Shell.Current.GoToAsync("..");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
