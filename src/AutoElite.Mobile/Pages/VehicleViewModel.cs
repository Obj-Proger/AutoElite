using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The state of the page of a car: where it is, its mileage, papers, services and journal. The instructor of the car
/// writes down the mileage and what happens to it, without a network too: what waits to be sent shows at once.
/// </summary>
public sealed class VehicleViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the identifier of the car.</summary>
    public const string VehicleParameter = "vehicle";

    // How many entries of the journal are shown before the button that shows them all.
    private const int JournalStart = 6;

    private readonly FleetBook _fleet;
    private readonly OfflineQueue _queue;
    private readonly OfflineSynchronizer _synchronizer;
    private readonly TimeProvider _timeProvider;
    private IReadOnlyList<JournalEntry> _journal = [];
    private Guid _vehicleId;
    private int? _odometerKm;
    private bool _showsWholeJournal;

    /// <summary>Initializes a new instance of the <see cref="VehicleViewModel"/> class.</summary>
    /// <param name="fleet">The cars of the school.</param>
    /// <param name="queue">The actions that wait to be sent.</param>
    /// <param name="synchronizer">Sends the actions.</param>
    /// <param name="timeProvider">The clock.</param>
    public VehicleViewModel(FleetBook fleet, OfflineQueue queue, OfflineSynchronizer synchronizer, TimeProvider timeProvider)
    {
        _fleet = fleet;
        _queue = queue;
        _synchronizer = synchronizer;
        _timeProvider = timeProvider;
        OdometerCommand = new Command(async () => await EnterOdometerAsync());
        AddCommand = new Command(async () => await Routes.OpenAsync(
            Routes.JournalEntry,
            new Dictionary<string, object> { [JournalEntryViewModel.VehicleParameter] = new JournalEntryRequest(_vehicleId, Name, _odometerKm) }));
        ShowAllCommand = new Command(() =>
        {
            _showsWholeJournal = true;
            ShowJournal();
        });
    }

    /// <summary>Gets the make and the model.</summary>
    public string Name
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the plate, the gearbox and whose the car is.</summary>
    public string Details
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets where the car is.</summary>
    public string? Status
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the tone of <see cref="Status"/>.</summary>
    public StatusTone StatusTone
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets why the car is in repair, or <see langword="null"/>.</summary>
    public string? Repair
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the mileage, without its unit.</summary>
    public string Odometer
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets when the mileage was written down, or that it waits to be sent.</summary>
    public string OdometerNote
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether a mileage is known.</summary>
    public bool HasOdometer
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the user writes down the mileage and the journal of this car.</summary>
    public bool CanWrite
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the papers that end soon, one in a line, or <see langword="null"/>.</summary>
    public string? SoonPapers
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the papers that have ended, one in a line, or <see langword="null"/>.</summary>
    public string? EndedPapers
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the services by the plan of the car.</summary>
    public IReadOnlyList<ServiceEntry> Services
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasServices));
        }
    } = [];

    /// <summary>Gets a value indicating whether the car has a plan of services.</summary>
    public bool HasServices => Services.Count > 0;

    /// <summary>Gets the papers in force.</summary>
    public IReadOnlyList<PaperEntry> Papers
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasPapers));
        }
    } = [];

    /// <summary>Gets a value indicating whether the car has papers.</summary>
    public bool HasPapers => Papers.Count > 0;

    /// <summary>Gets the entries of the journal shown, the last first.</summary>
    public IReadOnlyList<JournalEntry> Journal
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets a value indicating whether nothing has been written in the journal.</summary>
    public bool HasNoJournal
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether earlier entries of the journal are left out.</summary>
    public bool HasMore
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets why the car is not shown as it is now, or <see langword="null"/>.</summary>
    public string? Notice
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the car has been read.</summary>
    public bool IsRead
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that asks for the mileage and writes it down.</summary>
    public Command OdometerCommand { get; }

    /// <summary>Gets the command that opens a new entry of the journal.</summary>
    public Command AddCommand { get; }

    /// <summary>Gets the command that shows the whole journal.</summary>
    public Command ShowAllCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(VehicleParameter, out var value) && value is Guid vehicleId)
            _vehicleId = vehicleId;
    }

    /// <summary>Reads the car and shows what waits to be sent on top of it.</summary>
    /// <returns>A task that completes when the car is shown.</returns>
    public async Task LoadAsync()
    {
        try
        {
            var card = await _fleet.ReadCardAsync(_vehicleId, CancellationToken.None);
            var waiting = (await _queue.ListAsync(CancellationToken.None))
                .Where(action => !action.IsRejected)
                .Select(action => action.Action)
                .ToList();
            Show(card.Value, waiting);
            Notice = card.IsFromCache
                ? AppTexts.Format("Fleet.Offline", card.SavedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
            IsRead = true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private void Show(VehicleCard card, List<OfflineAction> waiting)
    {
        if (card.Vehicle is not { Vehicle: { } vehicle } item)
            return;

        var today = _timeProvider.Today();
        Name = FleetTexts.NameOf(vehicle);
        Details = LessonTexts.DetailsOf(
            vehicle.Plate,
            PracticeTexts.Gearbox(vehicle.Transmission),
            item.InstructorName is { } instructor ? PracticeTexts.ShortName(instructor) : AppTexts.Get("Fleet.NoInstructor"));
        (Status, StatusTone) = FleetTexts.StatusOf(item, today);
        Repair = item.IsInRepair == true ? item.RepairReason : null;
        CanWrite = card.MayWriteJournal == true && vehicle.IsActive != false;
        ShowOdometer(item, waiting, today);

        var papers = item.Papers ?? [];
        SoonPapers = LinesOf(papers, DueState.Soon, today);
        EndedPapers = LinesOf(papers, DueState.Overdue, today);
        Papers =
        [
            .. papers.Select((paper, index) => new PaperEntry(
                paper.KindName ?? string.Empty, FleetTexts.TermOf(paper, today), FleetTexts.ToneOf(paper.State), index > 0))
        ];
        Services =
        [
            .. (item.Maintenance ?? []).Select(work => new ServiceEntry(
                work.WorkName ?? string.Empty,
                FleetTexts.ShareOf(work, _odometerKm, today),
                FleetTexts.LeftOf(work, _odometerKm, today),
                FleetTexts.ToneOf(work.State)))
        ];

        var unsent = waiting.OfType<RecordVehicleEvent>().Where(entry => entry.VehicleId == _vehicleId).Reverse().Select(RowOf);
        _journal =
        [
            .. unsent.Concat((card.Journal ?? []).Select(entry => RowOf(entry, today)))
                .Select((row, index) => row with { HasLine = index > 0 })
        ];
        ShowJournal();
    }

    // The mileage the API knows, or the one the user has written down since, which waits to be sent.
    private void ShowOdometer(FleetVehicleItem item, List<OfflineAction> waiting, DateOnly today)
    {
        var unsent = waiting.OfType<RecordVehicleOdometer>().LastOrDefault(entry => entry.VehicleId == _vehicleId);
        _odometerKm = unsent?.OdometerKm ?? item.OdometerKm;
        HasOdometer = _odometerKm is not null;
        Odometer = _odometerKm?.ToString("#,0", CultureInfo.CurrentCulture) ?? AppTexts.Get("Fleet.OdometerUnknown");
        OdometerNote = unsent is not null
            ? AppTexts.Get("Fleet.Waiting")
            : item.OdometerAtUtc?.ToLocalTime() is { } at
                ? DateOnly.FromDateTime(at.DateTime) == today
                    ? AppTexts.Format("Fleet.OdometerToday", at.ToString("t", CultureInfo.CurrentCulture))
                    : AppTexts.Format("Fleet.OdometerAt", DayTexts.Of(DateOnly.FromDateTime(at.DateTime), today))
                : string.Empty;
    }

    private void ShowJournal()
    {
        Journal = _showsWholeJournal ? _journal : [.. _journal.Take(JournalStart)];
        HasMore = Journal.Count < _journal.Count;
        HasNoJournal = _journal.Count == 0;
    }

    private static string? LinesOf(List<VehiclePaperItem> papers, DueState state, DateOnly today) =>
        papers.Where(paper => paper.State == state)
            .Select(paper => $"{paper.KindName} {FleetTexts.TermOf(paper, today)}")
            .ToList() is { Count: > 0 } lines ? string.Join(Environment.NewLine, lines) : null;

    private static JournalEntry RowOf(VehicleEventItem entry, DateOnly today)
    {
        var (icon, tone) = FleetTexts.IconOf(entry.Kind);
        var name = entry.WorkName ?? FleetTexts.EventName(entry.Kind);
        var hasComment = !string.IsNullOrWhiteSpace(entry.Comment);

        return new JournalEntry(
            icon,
            tone,
            entry.WorkName is null && hasComment ? $"{name}: {entry.Comment}" : name,
            LessonTexts.DetailsOf(
                DayTexts.Of(entry.HappenedOn, today),
                entry.OdometerKm is { } km ? FleetTexts.Distance(km) : null,
                entry.CostAmount is { } cost ? ContractsViewModel.MoneyOf(cost, entry.CostCurrency) : null,
                entry.WorkName is not null && hasComment ? entry.Comment : null),
            HasLine: false);
    }

    private static JournalEntry RowOf(RecordVehicleEvent entry)
    {
        var (icon, tone) = FleetTexts.IconOf(entry.EventKind);
        var name = FleetTexts.EventName(entry.EventKind);

        return new JournalEntry(
            icon, tone, entry.Comment is { } comment ? $"{name}: {comment}" : name, AppTexts.Get("Fleet.Waiting"), HasLine: false);
    }

    private async Task EnterOdometerAsync()
    {
        var answer = await Shell.Current.DisplayPromptAsync(
            AppTexts.Get("Fleet.OdometerTitle"),
            _odometerKm is { } known ? AppTexts.Format("Fleet.OdometerNow", FleetTexts.Distance(known)) : AppTexts.Get("Fleet.OdometerFirst"),
            AppTexts.Get("Profile.Save"),
            AppTexts.Get("Common.Cancel"),
            maxLength: 9,
            keyboard: Keyboard.Numeric);
        if (answer is null)
            return;

        if (OdometerText.Read(answer) is not { } km)
        {
            Notice = AppTexts.Get("Completion.InvalidOdometer");

            return;
        }

        if (km < _odometerKm)
        {
            Notice = AppTexts.Format("Fleet.OdometerBelow", FleetTexts.Distance(_odometerKm.Value));

            return;
        }

        var result = await _synchronizer.SubmitAsync(new RecordVehicleOdometer(_vehicleId, km), CancellationToken.None);
        await LoadAsync();
        if (result.Rejected > 0)
            Notice = AppTexts.Get("Fleet.Refused");
    }
}

/// <summary>A mileage as it is typed.</summary>
internal static class OdometerText
{
    /// <summary>Reads a mileage; spaces between the thousands are fine.</summary>
    /// <param name="text">What was typed.</param>
    /// <returns>The kilometres, or <see langword="null"/> when it is not a whole number.</returns>
    public static int? Read(string? text)
    {
        var digits = string.Concat((text ?? string.Empty).Where(symbol => !char.IsWhiteSpace(symbol)));

        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;
    }
}
