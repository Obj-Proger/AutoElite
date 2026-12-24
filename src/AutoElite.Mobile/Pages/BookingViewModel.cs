using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// Booking a driving lesson by a student: the windows of their own instructor or, where the school allows it, of all the
/// instructors, by day for as long ahead as the school takes bookings. A window chosen shows until when it is cancelled
/// for free and takes a comment before it is booked. A window held for the student stands first, and without a time that
/// suits they join the waiting list. Booking needs the network, since others may take the window meanwhile.
/// </summary>
public sealed class BookingViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The navigation parameter that carries the <see cref="BookingRequest"/>, if a window is chosen already.</summary>
    public const string RequestParameter = "booking";

    // The windows of so many days are shown at first and added by the button, so that the page opens at once.
    private const int DaysAtOnce = 4;

    private readonly DrivingBooking _booking;
    private readonly PracticeBook _practiceBook;
    private readonly TimeProvider _timeProvider;
    private Guid? _contractId;
    private Guid? _chosenId;
    private bool? _choseAll;
    private int _shownDays = DaysAtOnce;
    private ContractPractice? _practice;
    private IReadOnlyList<DrivingSlotItem> _slots = [];

    /// <summary>Initializes a new instance of the <see cref="BookingViewModel"/> class.</summary>
    /// <param name="booking">The contracts of the student and their free slots.</param>
    /// <param name="practice">The practice of the contract, and the booking.</param>
    /// <param name="timeProvider">The clock.</param>
    public BookingViewModel(DrivingBooking booking, PracticeBook practice, TimeProvider timeProvider)
    {
        _booking = booking;
        _practiceBook = practice;
        _timeProvider = timeProvider;
        RefreshCommand = new Command(async () => await RefreshAsync());
        BookCommand = new Command(async () => await BookAsync(), () => !IsBusy && CanBook);
        ShowOwnCommand = new Command(() => ShowAll(false));
        ShowAllCommand = new Command(() => ShowAll(true));
        MoreCommand = new Command(ShowMore);
        InstructorCommand = new Command(async () => await OpenPracticeAsync(Routes.ChooseInstructor));
        WaitCommand = new Command(async () => await OpenPracticeAsync(Routes.WaitingList));
    }

    /// <summary>Gets the active contracts of the student, when there are several to choose from.</summary>
    public IReadOnlyList<ContractOption> Contracts
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasChoice));
        }
    } = [];

    /// <summary>Gets a value indicating whether the student chooses the contract.</summary>
    public bool HasChoice => Contracts.Count > 1;

    /// <summary>Gets the window held for the student, or <see langword="null"/>.</summary>
    public OfferedWindow? Offered
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasOffered));
        }
    }

    /// <summary>Gets a value indicating whether a window is held for the student.</summary>
    public bool HasOffered => Offered is not null;

    /// <summary>Gets a value indicating whether the instructor is shown: the own one, or that there is none yet.</summary>
    public bool HasInstructor
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the name of the own instructor, or that there is none yet.</summary>
    public string InstructorName
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the photo of the own instructor, if any.</summary>
    public Guid? InstructorPhotoId
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the vehicle of the own instructor, or what choosing one gives.</summary>
    public string InstructorLine
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the text of the button that chooses the own instructor.</summary>
    public string InstructorAction
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the student may choose their instructor themselves.</summary>
    public bool CanChangeInstructor
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the student switches between their own instructor and all of them.</summary>
    public bool HasScope
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the windows of all the instructors are shown.</summary>
    public bool ShowsAll
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(ShowsOwn));
        }
    }

    /// <summary>Gets a value indicating whether only the windows of the own instructor are shown.</summary>
    public bool ShowsOwn => !ShowsAll;

    /// <summary>Gets a value indicating whether there are windows on later days than those shown.</summary>
    public bool HasMore
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that shows the windows of more days.</summary>
    public Command MoreCommand { get; }

    /// <summary>Gets the days with free windows.</summary>
    public IReadOnlyList<SlotDay> Days
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets that there are no windows, or why they are not shown, or <see langword="null"/>.</summary>
    public string? EmptyText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets why the student cannot book now, such as a limit reached, or <see langword="null"/>.</summary>
    public string? Problem
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets that the windows were read earlier or cannot be read, or <see langword="null"/>.</summary>
    public string? Notice
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the student can join the waiting list.</summary>
    public bool CanWait
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets that the student waits for a window already, or that they can.</summary>
    public string WaitingTitle
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets what the student waits for, or what the list gives.</summary>
    public string WaitingLine
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether a window is chosen.</summary>
    public bool HasChosen
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets until when the lesson chosen is cancelled for free, or <see langword="null"/>.</summary>
    public string? Terms
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the text of the button that books, with the day and the time chosen.</summary>
    public string BookText
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the comment for the instructor.</summary>
    public string Comment
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets why the window was not booked, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether the page is being read again.</summary>
    public bool IsRefreshing
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that reads the windows again.</summary>
    public Command RefreshCommand { get; }

    /// <summary>Gets the command that books the window chosen.</summary>
    public Command BookCommand { get; }

    /// <summary>Gets the command that shows the windows of the own instructor.</summary>
    public Command ShowOwnCommand { get; }

    /// <summary>Gets the command that shows the windows of all the instructors.</summary>
    public Command ShowAllCommand { get; }

    /// <summary>Gets the command that opens the choice of the own instructor.</summary>
    public Command InstructorCommand { get; }

    /// <summary>Gets the command that opens the waiting list.</summary>
    public Command WaitCommand { get; }

    private bool IsBusy
    {
        get;
        set
        {
            field = value;
            BookCommand.ChangeCanExecute();
        }
    }

    private bool CanBook => _chosenId is not null && Problem is null;

    // Whether the school lets the student book with others: always, or while the own instructor has no windows.
    private bool MayBookOthers => _practice?.InstructorChoice switch
    {
        InstructorChoice.OwnOnly => _practice.OwnInstructor is null,
        InstructorChoice.OwnUnlessFull => _practice.OwnInstructorHasWindows != true,
        _ => true
    };

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(RequestParameter, out var value) || value is not BookingRequest request)
            return;

        _contractId = request.ContractId;
        _chosenId = request.SlotId;
    }

    /// <summary>Reads the contracts of the student, the practice of the one chosen and its free windows.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        IReadOnlyList<ContractListItem> contracts;
        try
        {
            contracts = (await _booking.ReadActiveContractsAsync(CancellationToken.None)).Value;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = AppTexts.Get("Booking.Unavailable");

            return;
        }

        Contracts =
        [
            .. contracts.Where(contract => contract.Id is not null).Select(contract => new ContractOption
            {
                Course = contract.CourseName ?? string.Empty,
                Number = contract.Number ?? string.Empty,
                SelectCommand = new Command(async () => await SelectAsync(contract.Id!.Value))
            })
        ];

        var chosen = contracts.FirstOrDefault(contract => contract.Id == _contractId)
            ?? contracts.FirstOrDefault(contract => contract.Id is not null);
        if (chosen?.Id is { } contractId)
            await SelectAsync(contractId);
        else
            EmptyText = AppTexts.Get("Booking.NoContract");
    }

    private async Task SelectAsync(Guid contractId)
    {
        if (_contractId != contractId)
            (_choseAll, _chosenId) = (null, null);

        _contractId = contractId;
        try
        {
            var practice = await _practiceBook.ReadAsync(contractId, CancellationToken.None);
            _practice = practice.Value;
            var lastDay = _practice.BookUntil is { } until
                ? DateOnly.FromDateTime(until.DateTime)
                : DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
            var slots = await _booking.ReadAvailableSlotsAsync(contractId, lastDay, CancellationToken.None);
            _slots =
            [
                .. slots.Value.Where(slot => slot is { Id: not null, StartUtc: not null, EndUtc: not null }).OrderBy(slot => slot.StartUtc)
            ];
            Notice = slots.IsFromCache
                ? AppTexts.Format("Booking.Offline", slots.SavedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
            Show(_practice, lastDay);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = AppTexts.Get("Booking.Unavailable");
        }
    }

    private void Show(ContractPractice practice, DateOnly lastDay)
    {
        Offered = OfferedWindow.Of(practice, _practiceBook, _timeProvider.GetUtcNow(), LoadAsync);
        Problem = string.IsNullOrWhiteSpace(practice.BookingProblem) ? null : practice.BookingProblem;

        var own = practice.OwnInstructor;
        CanChangeInstructor = practice.StudentChangesInstructor == true;
        HasInstructor = own is not null || CanChangeInstructor;
        InstructorName = own?.Name ?? AppTexts.Get("OwnInstructor.NoneYet");
        InstructorPhotoId = own?.PhotoDocumentId;
        var ownSlot = _slots.FirstOrDefault(slot => slot.InstructorId == own?.Id);
        InstructorLine = own is null
            ? AppTexts.Get("OwnInstructor.NoneYetHint")
            : ownSlot is null
                ? AppTexts.Get("OwnInstructor.Yours")
                : LessonTexts.DetailsOf(ownSlot.VehicleName, PracticeTexts.Gearbox(ownSlot.Transmission));
        InstructorAction = own is null ? AppTexts.Get("OwnInstructor.Choose") : AppTexts.Get("OwnInstructor.Change");

        CanWait = practice.WaitingListEnabled == true;
        WaitingTitle = practice.Waiting is null ? AppTexts.Get("Waiting.NoTime") : AppTexts.Get("Waiting.Waiting");
        WaitingLine = practice.Waiting is { } waiting ? PracticeTexts.WaitingFor(waiting) : AppTexts.Get("Waiting.NoTimeHint");

        // A window chosen on the schedule may be of another instructor, so all of them are shown with it.
        var chosen = _slots.FirstOrDefault(slot => slot.Id == _chosenId);
        HasScope = own is not null && MayBookOthers;
        ShowsAll = own is null
            || (MayBookOthers && (_choseAll ?? (chosen is null ? _slots.All(slot => slot.InstructorId != own.Id) : chosen.InstructorId != own.Id)));
        ShowDays(lastDay);
    }

    private void ShowDays(DateOnly lastDay)
    {
        var culture = CultureInfo.CurrentCulture;
        var ownId = _practice?.OwnInstructor?.Id;
        var days = _slots.Where(slot => ShowsAll || slot.InstructorId == ownId)
            .GroupBy(slot => slot.StartUtc!.Value.ToLocalTime().Date)
            .ToList();
        // A window chosen on the schedule is shown whatever its day.
        _shownDays = Math.Max(_shownDays, days.FindIndex(day => day.Any(slot => slot.Id == _chosenId)) + 1);
        HasMore = days.Count > _shownDays;
        Days =
        [
            .. days.Take(_shownDays).Select(day => new SlotDay(
                day.Key.ToString("ddd d MMMM", culture),
                [.. day.OrderByDescending(slot => slot.InstructorId == ownId).ThenBy(slot => slot.StartUtc).Select(slot => TileOf(slot, ownId))]))
        ];
        EmptyText = Days.Count == 0 ? AppTexts.Format("Booking.Empty", lastDay.ToString("d MMMM", culture)) : null;
        Choose(Days.SelectMany(day => day.Windows).FirstOrDefault(window => window.SlotId == _chosenId));
    }

    private WindowTile TileOf(DrivingSlotItem slot, Guid? ownId)
    {
        var start = slot.StartUtc!.Value;
        WindowTile? tile = null;
        tile = new WindowTile
        {
            SlotId = slot.Id!.Value,
            Start = start,
            Time = string.Create(CultureInfo.CurrentCulture, $"{start.ToLocalTime():t}–{slot.EndUtc!.Value.ToLocalTime():t}"),
            Instructor = ShowsAll
                ? LessonTexts.DetailsOf(
                    PracticeTexts.ShortName(slot.InstructorName), slot.InstructorId == ownId ? AppTexts.Get("Booking.IsOwn") : null)
                : null,
            Place = string.IsNullOrWhiteSpace(slot.PlaceName) ? AppTexts.Get("Booking.PlaceLater") : slot.PlaceName,
            ChooseCommand = new Command(() => Choose(tile))
        };

        return tile;
    }

    private void Choose(WindowTile? chosen)
    {
        _chosenId = chosen?.SlotId;
        foreach (var window in Days.SelectMany(day => day.Windows))
            window.IsChosen = window == chosen;

        Message = null;
        HasChosen = chosen is not null;
        if (chosen is not null && _practice is { } practice)
        {
            Terms = PracticeTexts.CancellationTerms(practice, chosen.Start, _timeProvider.GetUtcNow());
            BookText = AppTexts.Format("Booking.BookAt", chosen.Start.ToLocalTime().ToString("ddd HH:mm", CultureInfo.CurrentCulture));
        }

        BookCommand.ChangeCanExecute();
    }

    private void ShowAll(bool all)
    {
        if (_practice?.BookUntil is not { } until || ShowsAll == all)
            return;

        _choseAll = all;
        _chosenId = null;
        _shownDays = DaysAtOnce;
        ShowsAll = all;
        ShowDays(DateOnly.FromDateTime(until.DateTime));
    }

    private void ShowMore()
    {
        _shownDays += DaysAtOnce;
        if (_practice?.BookUntil is { } until)
            ShowDays(DateOnly.FromDateTime(until.DateTime));
    }

    private Task OpenPracticeAsync(string route) => _contractId is { } contractId
        ? Routes.OpenAsync(
            route, new Dictionary<string, object> { [ChooseInstructorViewModel.ContractParameter] = new ContractPracticeRequest(contractId) })
        : Task.CompletedTask;

    private async Task BookAsync()
    {
        if (_chosenId is not { } slotId || _contractId is not { } contractId)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            await _practiceBook.BookAsync(
                slotId, contractId, string.IsNullOrWhiteSpace(Comment) ? null : Comment.Trim(), CancellationToken.None);
            await Shell.Current.DisplayAlertAsync(
                AppTexts.Get("Booking.Title"), AppTexts.Get("Booking.Booked"), AppTexts.Get("Common.Ok"));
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
