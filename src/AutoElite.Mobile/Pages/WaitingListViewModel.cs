using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// What a student on the waiting list waits for: windows of their own instructor or of anyone fitting, the days, the
/// hours and until which day. A window that opens is held for them for a while. They change what they wait for or leave
/// the list here; it needs the network.
/// </summary>
public sealed class WaitingListViewModel : ViewModel, IQueryAttributable
{
    // How long a new entry waits unless the student chooses another day.
    private const int DefaultDays = 14;

    private readonly PracticeBook _practice;
    private readonly TimeProvider _timeProvider;
    private Guid? _contractId;
    private Guid? _ownId;
    private bool _isLoaded;

    /// <summary>Initializes a new instance of the <see cref="WaitingListViewModel"/> class.</summary>
    /// <param name="practice">The practice of the contract, and its place on the list.</param>
    /// <param name="timeProvider">The clock.</param>
    public WaitingListViewModel(PracticeBook practice, TimeProvider timeProvider)
    {
        _practice = practice;
        _timeProvider = timeProvider;
        Today = _timeProvider.GetLocalNow().Date;
        Until = Today.AddDays(DefaultDays);
        Days = [.. PracticeTexts.WeekDays.Select(DayOf)];
        ChooseOwnCommand = new Command(() => IsOwn = true);
        ChooseAnyCommand = new Command(() => IsOwn = false);
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy && _contractId is not null);
        LeaveCommand = new Command(async () => await LeaveAsync(), () => !IsBusy);
    }

    /// <summary>Gets how the list works, with how long a window is held.</summary>
    public string? Hint
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the student has an own instructor to wait for.</summary>
    public bool HasOwn
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the name of the own instructor.</summary>
    public string OwnName
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether only the windows of the own instructor are waited for.</summary>
    public bool IsOwn
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(IsAny));
        }
    }

    /// <summary>Gets a value indicating whether the windows of any fitting instructor are waited for.</summary>
    public bool IsAny => !IsOwn;

    /// <summary>Gets the days of the week to choose.</summary>
    public IReadOnlyList<ChoiceEntry> Days { get; }

    /// <summary>Gets or sets from which time of the day a window suits.</summary>
    public TimeSpan From
    {
        get;
        set => SetProperty(ref field, value);
    } = TimeSpan.FromHours(17);

    /// <summary>Gets or sets until which time of the day a window suits.</summary>
    public TimeSpan To
    {
        get;
        set => SetProperty(ref field, value);
    } = TimeSpan.FromHours(21);

    /// <summary>Gets the first day that can be chosen.</summary>
    public DateTime Today { get; }

    /// <summary>Gets or sets the last day the student waits.</summary>
    public DateTime Until
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the student is on the list already.</summary>
    public bool IsWaiting
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(SaveText));
        }
    }

    /// <summary>Gets the text of the button: joining the list or saving the changes.</summary>
    public string SaveText => IsWaiting ? AppTexts.Get("Waiting.Save") : AppTexts.Get("Waiting.Join");

    /// <summary>Gets what is missing or why the list did not take the wish, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the page saves.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            SaveCommand.ChangeCanExecute();
            LeaveCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that waits for the own instructor.</summary>
    public Command ChooseOwnCommand { get; }

    /// <summary>Gets the command that waits for any fitting instructor.</summary>
    public Command ChooseAnyCommand { get; }

    /// <summary>Gets the command that joins the list or saves the changes.</summary>
    public Command SaveCommand { get; }

    /// <summary>Gets the command that leaves the list.</summary>
    public Command LeaveCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(ChooseInstructorViewModel.ContractParameter, out var value) || value is not ContractPracticeRequest request)
            return;

        _contractId = request.ContractId;
        _isLoaded = false;
        SaveCommand.ChangeCanExecute();
    }

    /// <summary>Reads what the student waits for already, or starts from the evenings of the next two weeks.</summary>
    /// <returns>A task that completes when the page shows it.</returns>
    public async Task LoadAsync()
    {
        if (_isLoaded || _contractId is not { } contractId)
            return;

        try
        {
            var practice = (await _practice.ReadAsync(contractId, CancellationToken.None)).Value;
            _isLoaded = true;
            _ownId = practice.OwnInstructor?.Id;
            HasOwn = _ownId is not null;
            OwnName = practice.OwnInstructor?.Name ?? string.Empty;
            Hint = AppTexts.Format("Waiting.Hint", AppCounts.Minutes(practice.HoldMinutes ?? 0));

            var waiting = practice.Waiting;
            IsWaiting = waiting is not null;
            IsOwn = HasOwn && (waiting is null || waiting.InstructorId is not null);
            if (waiting is null)
                return;

            for (var index = 0; index < Days.Count; index++)
                Days[index].IsChosen = waiting.Days?.Contains(PracticeTexts.WeekDays[index]) == true;

            if (waiting is { FromTime: { } from, ToTime: { } to })
                (From, To) = (new TimeSpan(from.Hour, from.Minute, 0), new TimeSpan(to.Hour, to.Minute, 0));

            if (waiting.UntilDate is { } until && until.DateTime >= Today)
                Until = until.DateTime;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
    }

    private static ChoiceEntry DayOf(DayOfWeekObject day)
    {
        ChoiceEntry? entry = null;
        entry = new ChoiceEntry
        {
            Name = PracticeTexts.DayName(day),
            IsChosen = true,
            ChooseCommand = new Command(() => entry!.IsChosen = !entry.IsChosen)
        };

        return entry;
    }

    private async Task SaveAsync()
    {
        var days = PracticeTexts.WeekDays.Where((_, index) => Days[index].IsChosen).Select(day => (DayOfWeekObject?)day).ToList();
        Message = days.Count == 0 ? AppTexts.Get("Waiting.MissingDays")
            : To <= From ? AppTexts.Get("Waiting.MissingTime")
            : null;
        if (Message is not null)
            return;

        await RunAsync(contractId => _practice.WaitAsync(
            new JoinWaitingListCommand
            {
                ContractId = contractId,
                InstructorId = IsOwn ? _ownId : null,
                Days = days,
                FromTime = new Time(From.Hours, From.Minutes, 0),
                ToTime = new Time(To.Hours, To.Minutes, 0),
                UntilDate = new Date(Until.Year, Until.Month, Until.Day)
            },
            CancellationToken.None));
    }

    private Task LeaveAsync() => RunAsync(contractId => _practice.StopWaitingAsync(contractId, CancellationToken.None));

    private async Task RunAsync(Func<Guid, Task> change)
    {
        if (_contractId is not { } contractId)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            await change(contractId);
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
