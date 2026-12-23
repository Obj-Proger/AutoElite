using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A theory lesson to cancel: the reason the students read, whether the topics of the lesson shift on to the lessons
/// after it (the default, adding a lesson by the template of the group at the end) or stay not covered, and what that
/// changes, worked out before anything is done. It needs the network, as it changes the schedule of the whole group.
/// </summary>
public sealed class CancelTheoryLessonViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the <see cref="TheoryLessonRequest"/>.</summary>
    public const string LessonParameter = "lesson";

    private readonly TheoryOffice _office;
    private TheoryLessonRequest? _request;
    private int _version;

    /// <summary>Initializes a new instance of the <see cref="CancelTheoryLessonViewModel"/> class.</summary>
    /// <param name="office">Changes the schedule of the group.</param>
    public CancelTheoryLessonViewModel(TheoryOffice office)
    {
        _office = office;
        ShiftCommand = new Command(async () => await ChooseAsync(shift: true));
        OnlyThisCommand = new Command(async () => await ChooseAsync(shift: false));
        CancelCommand = new Command(async () => await CancelAsync(), () => !IsBusy);
    }

    /// <summary>Gets the day and the time of the lesson.</summary>
    public string When
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the topics and the group of the lesson.</summary>
    public string Lesson
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets why the lesson is cancelled, which the students read.</summary>
    public string Reason
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the topics shift on to the lessons after it.</summary>
    public bool Shifts
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(StaysAlone));
        }
    } = true;

    /// <summary>Gets a value indicating whether only this lesson is cancelled.</summary>
    public bool StaysAlone => !Shifts;

    /// <summary>Gets what the change does to the lessons after it.</summary>
    public string Summary
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the first lessons whose topics shift and the lessons added by the template at the end.</summary>
    public IReadOnlyList<ChangeLine> Changes
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets why the change cannot be worked out or done, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the change is being worked out or done.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                CancelCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that shifts the topics on.</summary>
    public Command ShiftCommand { get; }

    /// <summary>Gets the command that cancels only this lesson.</summary>
    public Command OnlyThisCommand { get; }

    /// <summary>Gets the command that cancels the lesson.</summary>
    public Command CancelCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(LessonParameter, out var value) || value is not TheoryLessonRequest request)
            return;

        _request = request;
        When = request.End is { } end ? LessonTexts.TimeOf(request.Start, end) : LessonTexts.StartOf(request.Start);
        Lesson = request.Title ?? string.Empty;
    }

    /// <summary>Works out what cancelling does with the choice shown.</summary>
    /// <returns>A task that completes when the page shows it.</returns>
    public Task LoadAsync() => PreviewAsync();

    private async Task ChooseAsync(bool shift)
    {
        Shifts = shift;
        await PreviewAsync();
    }

    private TheoryLessonChange? Change() => _request?.LessonId is { } lessonId
        ? new TheoryLessonChange
        {
            LessonId = lessonId,
            Kind = LessonChangeKind.Cancel,
            ShiftTopics = Shifts,
            Reason = string.IsNullOrWhiteSpace(Reason) ? null : Reason.Trim()
        }
        : null;

    private async Task PreviewAsync()
    {
        if (Change() is not { } change)
            return;

        // A later choice replaces what an earlier one was still working out.
        var version = ++_version;
        Message = null;
        try
        {
            var preview = await _office.PreviewChangeAsync(change, CancellationToken.None);
            if (version != _version)
                return;

            Show(preview);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            if (version == _version)
                Message = ProblemTexts.Of(exception);
        }
    }

    private void Show(LessonChangePreview preview)
    {
        var shifted = preview.Shifted ?? [];
        var added = preview.Added ?? [];
        if (!Shifts)
        {
            Summary = AppTexts.Get("CancelLesson.Alone");
            Changes = [];

            return;
        }

        var parts = new List<string> { AppTexts.Format("CancelLesson.ShiftNote", shifted.Count) };
        if (preview.LeftHours is > 0 and var left)
            parts.Add(AppTexts.Format("CancelLesson.LeftNote", TheoryTexts.Hours(left)));

        Summary = string.Join(" ", parts);
        Changes =
        [
            .. shifted.Where(item => item is { StartUtc: not null, EndUtc: not null }).Take(4).Select(item => new ChangeLine(
                LessonTexts.TimeOf(item.StartUtc!.Value, item.EndUtc!.Value), TheoryTexts.Parts(item.Before), TheoryTexts.Parts(item.After), IsAdded: false)),
            .. added.Where(item => item is { StartUtc: not null, EndUtc: not null }).Select(item => new ChangeLine(
                LessonTexts.TimeOf(item.StartUtc!.Value, item.EndUtc!.Value), AppTexts.Get("CancelLesson.Added"), TheoryTexts.Parts(item.Parts), IsAdded: true))
        ];
    }

    private async Task CancelAsync()
    {
        if (string.IsNullOrWhiteSpace(Reason))
        {
            Message = AppTexts.Get("CancelLesson.MissingReason");

            return;
        }

        if (Change() is not { } change)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            await _office.ChangeAsync(change, CancellationToken.None);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
