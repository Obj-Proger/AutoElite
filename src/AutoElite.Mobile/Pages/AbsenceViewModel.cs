using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The state of the page where the user asks for a vacation or tells about a sick leave. Before it is sent the page tells
/// what it does to the schedule; under it are the absences entered before, which can be called off while they last.
/// </summary>
public sealed class AbsenceViewModel : ViewModel
{
    private static readonly AbsenceKind[] _kinds = [AbsenceKind.Vacation, AbsenceKind.SickLeave, AbsenceKind.Other];

    private readonly OwnWork _work;
    private readonly TimeProvider _timeProvider;
    private AbsenceKind _kind = AbsenceKind.Vacation;
    private int _previews;

    /// <summary>Initializes a new instance of the <see cref="AbsenceViewModel"/> class.</summary>
    /// <param name="work">The own work of the user.</param>
    /// <param name="timeProvider">The clock.</param>
    public AbsenceViewModel(OwnWork work, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _work = work;
        _timeProvider = timeProvider;
        From = Until = timeProvider.GetLocalNow().Date.AddDays(1);
        Kinds =
        [
            .. _kinds.Select(kind => new ChoiceEntry
            {
                Name = NameOf(kind),
                IsChosen = kind == _kind,
                ChooseCommand = new Command(() => Choose(kind))
            })
        ];
        SendCommand = new Command(async () => await SendAsync(), () => !IsBusy);
    }

    /// <summary>Gets the kinds of absence to choose from.</summary>
    public IReadOnlyList<ChoiceEntry> Kinds { get; }

    /// <summary>Gets or sets the first day away; the last day follows when it would be earlier.</summary>
    public DateTime From
    {
        get;
        set
        {
            if (!SetProperty(ref field, value))
                return;

            if (Until < value)
                Until = value;
            else
                _ = PreviewAsync();
        }
    }

    /// <summary>Gets or sets the last day away.</summary>
    public DateTime Until
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                _ = PreviewAsync();
        }
    }

    /// <summary>Gets or sets the comment.</summary>
    public string Comment
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the lessons and windows of those days, or <see langword="null"/>.</summary>
    public string? Windows
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets what else falls on those days, or that nothing does.</summary>
    public string? Rest
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the user asks for a vacation, which an administrator may have to approve.</summary>
    public bool IsVacation => _kind == AbsenceKind.Vacation;

    /// <summary>Gets what the button does: asks for a vacation or tells about an absence.</summary>
    public string SendText => IsVacation ? AppTexts.Get("Absence.Ask") : AppTexts.Get("Absence.Tell");

    /// <summary>Gets the absences entered before, the last first.</summary>
    public IReadOnlyList<AbsenceEntry> Items
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasItems));
        }
    } = [];

    /// <summary>Gets a value indicating whether there are absences.</summary>
    public bool HasItems => Items.Count > 0;

    /// <summary>Gets why the page is not up to date or a change failed, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets what became of the absence just sent, or <see langword="null"/>.</summary>
    public string? Done
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether a change is being sent.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                SendCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that enters the absence.</summary>
    public Command SendCommand { get; }

    /// <summary>Reads the absences of the user and what falls on the days chosen.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        try
        {
            var card = await _work.ReadCardAsync(CancellationToken.None);
            var today = _timeProvider.Today();
            Items =
            [
                .. (card.Value.Absences ?? [])
                    .OrderByDescending(absence => PathTexts.DayOf(absence.From))
                    .Select((absence, index) => EntryOf(absence, index > 0, today))
            ];
            Message = card.IsFromCache
                ? AppTexts.Format("Fleet.Offline", card.SavedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }

        await PreviewAsync();
    }

    private static string NameOf(AbsenceKind? kind) => kind switch
    {
        AbsenceKind.Vacation => AppTexts.Get("Absence.Vacation"),
        AbsenceKind.SickLeave => AppTexts.Get("Absence.SickLeave"),
        _ => AppTexts.Get("Absence.Other")
    };

    private AbsenceEntry EntryOf(AbsenceItem absence, bool hasLine, DateOnly today)
    {
        var from = PathTexts.DayOf(absence.From) ?? today;
        var until = PathTexts.DayOf(absence.Until) ?? from;
        var (status, tone) = absence.Status switch
        {
            AbsenceStatus.Requested => (AppTexts.Get("Absence.Requested"), StatusTone.Warning),
            AbsenceStatus.Declined => (AppTexts.Get("Absence.Declined"), StatusTone.Danger),
            AbsenceStatus.Cancelled => (AppTexts.Get("Absence.Cancelled"), StatusTone.Neutral),
            _ when until < today => (AppTexts.Get("Absence.Over"), StatusTone.Neutral),
            _ when from <= today => (AppTexts.Get("Absence.Now"), StatusTone.Accent),
            _ => (AppTexts.Get("Absence.Approved"), StatusTone.Success)
        };
        var title = $"{NameOf(absence.Kind)}, {DayTexts.Period(from, until, today)}";

        return new AbsenceEntry(
            title,
            LessonTexts.DetailsOf(
                absence.Comment,
                absence.DecisionNote,
                absence.StandInName is { } standIn ? AppTexts.Format("Absence.StandIn", PracticeTexts.ShortName(standIn)) : null),
            status,
            tone,
            absence is { MayChange: true, Id: { } id } ? new Command(async () => await CancelAsync(id, title)) : null,
            hasLine);
    }

    private void Choose(AbsenceKind kind)
    {
        _kind = kind;
        for (var index = 0; index < _kinds.Length; index++)
            Kinds[index].IsChosen = _kinds[index] == kind;
        OnPropertyChanged(nameof(IsVacation));
        OnPropertyChanged(nameof(SendText));
    }

    // Tells what falls on the days chosen; only the answer for the last choice is shown, and without a network nothing is.
    private async Task PreviewAsync()
    {
        var number = ++_previews;
        AbsencePreview? preview = null;
        try
        {
            preview = await _work.PreviewAbsenceAsync(
                DateOnly.FromDateTime(From), DateOnly.FromDateTime(Until), CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The absence can still be sent; the schedule follows it all the same.
        }

        if (number != _previews)
            return;

        var (lessons, windows) = (preview?.DrivingLessons ?? 0, preview?.FreeWindows ?? 0);
        Windows = lessons + windows > 0
            ? AppTexts.Format("Absence.Windows", AppCounts.Bookings(lessons), AppCounts.FreeWindows(windows))
            : null;
        var rest = new List<string>();
        if (preview?.TheoryLessons is > 0 and var theory)
            rest.Add(AppTexts.Format("Absence.TheoryLessons", theory));
        if (preview?.OpenTasks is > 0 and var tasks)
            rest.Add(AppTexts.Format("Absence.OpenTasks", tasks));
        Rest = preview is null ? null
            : rest.Count > 0 ? string.Join(Environment.NewLine, rest)
            : Windows is null ? AppTexts.Get("Absence.NothingPlanned") : null;
    }

    private async Task SendAsync()
    {
        await ChangeAsync(async token =>
        {
            var outcome = await _work.EnterAbsenceAsync(
                _kind,
                DateOnly.FromDateTime(From),
                DateOnly.FromDateTime(Until),
                string.IsNullOrWhiteSpace(Comment) ? null : Comment.Trim(),
                token);
            Comment = string.Empty;

            return outcome.Status == AbsenceStatus.Requested ? AppTexts.Get("Absence.Sent") : AppTexts.Get("Absence.Entered");
        });
    }

    private async Task CancelAsync(Guid absenceId, string title)
    {
        var isConfirmed = await Shell.Current.DisplayAlertAsync(
            AppTexts.Get("Absence.CallOff"), title, AppTexts.Get("Absence.CallOff"), AppTexts.Get("Common.Close"));
        if (!isConfirmed)
            return;

        await ChangeAsync(async token =>
        {
            await _work.CancelAbsenceAsync(absenceId, token);

            return AppTexts.Get("Absence.CalledOff");
        });
    }

    private async Task ChangeAsync(Func<CancellationToken, Task<string>> change)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        (Message, Done) = (null, null);
        try
        {
            var done = await change(CancellationToken.None);
            await LoadAsync();
            Done = done;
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
