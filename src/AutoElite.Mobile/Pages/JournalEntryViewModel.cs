using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The state of the page of a new entry of the journal of a car: what happened, when, at which mileage, what was done and
/// what it cost. The entry goes through the queue, so that it can be written in a garage without a network.
/// </summary>
public sealed class JournalEntryViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the car.</summary>
    public const string VehicleParameter = "vehicle";

    private static readonly VehicleEventKind[] _kinds =
        [VehicleEventKind.Maintenance, VehicleEventKind.Repair, VehicleEventKind.Accident, VehicleEventKind.Tyres, VehicleEventKind.Other];

    private readonly FleetBook _fleet;
    private readonly OfflineSynchronizer _synchronizer;
    private readonly TimeProvider _timeProvider;
    private JournalEntryRequest? _request;
    private VehicleEventKind _kind = VehicleEventKind.Maintenance;
    private List<Guid> _workIds = [];

    /// <summary>Initializes a new instance of the <see cref="JournalEntryViewModel"/> class.</summary>
    /// <param name="fleet">The cars of the school.</param>
    /// <param name="synchronizer">Sends the entry.</param>
    /// <param name="timeProvider">The clock.</param>
    public JournalEntryViewModel(FleetBook fleet, OfflineSynchronizer synchronizer, TimeProvider timeProvider)
    {
        _fleet = fleet;
        _synchronizer = synchronizer;
        _timeProvider = timeProvider;
        Kinds =
        [
            .. _kinds.Select(kind => new ChoiceEntry
            {
                Name = FleetTexts.EventName(kind),
                IsChosen = kind == _kind,
                ChooseCommand = new Command(() => Choose(kind))
            })
        ];
        Today = _timeProvider.GetLocalNow().Date;
        Day = Today;
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy);
    }

    /// <summary>Gets the name of the car.</summary>
    public string Vehicle
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the kinds of entries to choose from.</summary>
    public IReadOnlyList<ChoiceEntry> Kinds { get; }

    /// <summary>Gets the current day, the last one an entry can have.</summary>
    public DateTime Today { get; }

    /// <summary>Gets or sets the day it happened.</summary>
    public DateTime Day
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets the names of the kinds of work.</summary>
    public IReadOnlyList<string> Works
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets or sets the kind of work chosen, or -1.</summary>
    public int WorkIndex
    {
        get;
        set => SetProperty(ref field, value);
    } = -1;

    /// <summary>Gets a value indicating whether the entry names a kind of work.</summary>
    public bool HasWork => _kind is VehicleEventKind.Maintenance or VehicleEventKind.Tyres;

    /// <summary>Gets or sets the mileage typed.</summary>
    public string Odometer
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the mileage of the car now, as an example.</summary>
    public string? OdometerHint
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets the cost typed.</summary>
    public string Cost
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the details.</summary>
    public string Comment
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets why the entry is not saved, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the entry is being saved.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                SaveCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that saves the entry.</summary>
    public Command SaveCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(VehicleParameter, out var value) || value is not JournalEntryRequest request)
            return;

        _request = request;
        Vehicle = request.VehicleName;
        OdometerHint = request.OdometerKm?.ToString("#,0", CultureInfo.CurrentCulture);
    }

    /// <summary>Reads the kinds of work of the school.</summary>
    /// <returns>A task that completes when they can be chosen.</returns>
    public async Task LoadAsync()
    {
        if (_workIds.Count > 0)
            return;

        try
        {
            var works = (await _fleet.ReadWorksAsync(CancellationToken.None)).Value
                .Where(work => work.IsHidden != true && work.Id is not null)
                .ToList();
            _workIds = [.. works.Select(work => work.Id!.Value)];
            Works = [.. works.Select(work => work.Name ?? string.Empty)];
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
    }

    private void Choose(VehicleEventKind kind)
    {
        _kind = kind;
        for (var index = 0; index < _kinds.Length; index++)
            Kinds[index].IsChosen = _kinds[index] == kind;
        OnPropertyChanged(nameof(HasWork));
    }

    // What is wrong with the fields, or nothing.
    private string? Check(out int? odometerKm, out decimal? cost)
    {
        odometerKm = OdometerText.Read(Odometer);
        cost = null;
        if (!string.IsNullOrWhiteSpace(Odometer) && odometerKm is null)
            return AppTexts.Get("Completion.InvalidOdometer");

        var typed = string.Concat(Cost.Where(symbol => !char.IsWhiteSpace(symbol))).Replace(',', '.');
        if (typed.Length > 0)
        {
            if (!decimal.TryParse(typed, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount))
                return AppTexts.Get("Journal.InvalidCost");

            cost = decimal.Round(amount, 2);
        }

        return _kind == VehicleEventKind.Maintenance && WorkIndex < 0 ? AppTexts.Get("Journal.ChooseWork") : null;
    }

    private async Task SaveAsync()
    {
        if (_request is not { } request)
            return;

        Message = Check(out var odometerKm, out var cost);
        if (Message is not null)
            return;

        IsBusy = true;
        try
        {
            var result = await _synchronizer.SubmitAsync(
                new RecordVehicleEvent(
                    Guid.CreateVersion7(),
                    request.VehicleId,
                    _kind,
                    DateOnly.FromDateTime(Day),
                    HasWork && WorkIndex >= 0 ? _workIds[WorkIndex] : null,
                    odometerKm,
                    cost,
                    string.IsNullOrWhiteSpace(Comment) ? null : Comment.Trim()),
                CancellationToken.None);
            if (result.Rejected > 0)
                Message = AppTexts.Get("Journal.Refused");
            else
                await Shell.Current.GoToAsync("..");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
