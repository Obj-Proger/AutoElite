using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A new practice slot of a driving instructor: its day, start and length, the vehicle, which decides the category
/// and the gearbox of the students who can book it, and the place where the lesson starts, if any. The API
/// checks that the instructor and the vehicle are free then; offering needs the network. The vehicle, the place and the
/// length of the typical week of the instructor are chosen at first.
/// </summary>
public sealed class OfferSlotViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The navigation parameter that carries the <see cref="SlotRequest"/>.</summary>
    public const string SlotParameter = "slot";

    // The lengths a slot can have, in minutes.
    private static readonly int[] _lengths = [45, 60, 90, 120, 180, 240];

    private readonly SlotOffers _offers;
    private readonly PracticeBook _practice;
    private readonly TimeProvider _timeProvider;
    private StartChoices? _starts;
    private IReadOnlyList<Guid> _vehicleIds = [];
    private IReadOnlyList<Guid?> _placeIds = [];

    /// <summary>Initializes a new instance of the <see cref="OfferSlotViewModel"/> class.</summary>
    /// <param name="offers">The slots of the instructor.</param>
    /// <param name="practice">The typical week of the instructor.</param>
    /// <param name="timeProvider">The clock.</param>
    public OfferSlotViewModel(SlotOffers offers, PracticeBook practice, TimeProvider timeProvider)
    {
        _offers = offers;
        _practice = practice;
        _timeProvider = timeProvider;
        Lengths = [.. _lengths.Select(LengthName)];
        LengthIndex = Array.IndexOf(_lengths, 90);
        OfferCommand = new Command(async () => await OfferAsync(), () => !IsBusy);
        Choose(_timeProvider.GetLocalNow().AddHours(1));
    }

    /// <summary>Gets the days the slot can be on, from today.</summary>
    public IReadOnlyList<string> Days
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets or sets the day, by its position.</summary>
    public int DayIndex
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets the times the slot can start at, every half hour.</summary>
    public IReadOnlyList<string> Times
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets or sets the start, by its position.</summary>
    public int TimeIndex
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets the lengths the slot can have, up to 4 hours.</summary>
    public IReadOnlyList<string> Lengths { get; }

    /// <summary>Gets or sets the length, by its position.</summary>
    public int LengthIndex
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets the vehicles in service, by name and plate.</summary>
    public IReadOnlyList<string> Vehicles
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets or sets the vehicle, by its position.</summary>
    public int VehicleIndex
    {
        get;
        set => SetProperty(ref field, value);
    } = -1;

    /// <summary>Gets the places, after the choice of none and before another place, which is typed.</summary>
    public IReadOnlyList<string> Places
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets or sets the place, by its position; the first is none and the last another place.</summary>
    public int PlaceIndex
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(IsOtherPlace));
        }
    }

    /// <summary>Gets a value indicating whether the place is typed rather than chosen from the list.</summary>
    public bool IsOtherPlace => _placeIds.Count > 0 && PlaceIndex == _placeIds.Count;

    /// <summary>Gets or sets another place, as the instructor types it.</summary>
    public string OtherPlace
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets why the slot could not be offered, or that the lists are from the device, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasMessage));
        }
    }

    /// <summary>Gets a value indicating whether there is a message.</summary>
    public bool HasMessage => Message is not null;

    /// <summary>Gets a value indicating whether the slot is being offered.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OfferCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that offers the slot.</summary>
    public Command OfferCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(SlotParameter, out var value) && value is SlotRequest request)
            Choose(request.Start);
    }

    /// <summary>Reads the vehicles and the places.</summary>
    /// <returns>A task that completes when they can be chosen.</returns>
    public async Task LoadAsync()
    {
        try
        {
            var vehicles = await _offers.ReadVehiclesAsync(CancellationToken.None);
            var listed = await _offers.ReadPlacesAsync(CancellationToken.None);
            var week = await ReadTypicalWeekAsync();
            List<VehicleItem> usable = [.. vehicles.Value.Where(vehicle => vehicle.Id is not null)];
            _vehicleIds = [.. usable.Select(vehicle => vehicle.Id!.Value)];
            Vehicles = [.. usable.Select(VehicleName)];
            VehicleIndex = usable.Count == 1 ? 0 : usable.FindIndex(vehicle => vehicle.Id == week?.VehicleId);
            List<PlaceItem> places = [.. listed.Value.Where(place => place.Id is not null)];
            _placeIds = [null, .. places.Select(place => place.Id)];
            Places = [AppTexts.Get("OfferSlot.NoPlace"), .. places.Select(place => place.Name ?? string.Empty), AppTexts.Get("OfferSlot.OtherPlace")];
            OtherPlace = week?.PlaceText ?? string.Empty;
            PlaceIndex = week?.PlaceId is { } placeId
                ? Math.Max(0, places.FindIndex(place => place.Id == placeId) + 1)
                : OtherPlace.Length > 0 ? _placeIds.Count : 0;
            if (Array.IndexOf(_lengths, week?.LessonMinutes ?? 0) is >= 0 and var length)
                LengthIndex = length;
            Message = usable.Count == 0
                ? AppTexts.Get("OfferSlot.NoVehicles")
                : vehicles.IsFromCache ? AppTexts.Get("OfferSlot.Offline") : null;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
    }

    // The typical week only fills the form at first, so the page works without it.
    private async Task<TypicalWeekDetails?> ReadTypicalWeekAsync()
    {
        try
        {
            return await _practice.ReadTypicalWeekAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    private static string LengthName(int minutes) => TodayCards.DurationOf(TimeSpan.FromMinutes(minutes));

    /// <summary>Gives the name of a vehicle with its plate and gearbox.</summary>
    /// <param name="vehicle">The vehicle.</param>
    /// <returns>The name.</returns>
    internal static string VehicleName(VehicleItem vehicle) =>
        string.Join(
            " · ",
            new[]
            {
                string.Join(' ', new[] { vehicle.Make, vehicle.Model }.Where(part => !string.IsNullOrWhiteSpace(part))),
                vehicle.Plate,
                PracticeTexts.Gearbox(vehicle.Transmission)
            }.Where(part => !string.IsNullOrWhiteSpace(part)));

    // Fills the days and times so that the start chosen on the schedule is among them, at the nearest half hour allowed.
    private void Choose(DateTimeOffset start)
    {
        _starts = StartChoices.Around(start, DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime));
        Days = _starts.DayNames;
        DayIndex = _starts.DayIndex;
        Times = _starts.TimeNames;
        TimeIndex = _starts.TimeIndex;
    }

    private async Task OfferAsync()
    {
        if (VehicleIndex < 0 || VehicleIndex >= _vehicleIds.Count)
        {
            Message = AppTexts.Get("OfferSlot.ChooseVehicle");

            return;
        }

        var start = _starts!.StartAt(DayIndex, TimeIndex);
        var end = start.AddMinutes(_lengths[Math.Max(0, LengthIndex)]);
        if (start <= _timeProvider.GetUtcNow())
        {
            Message = AppTexts.Get("OfferSlot.InThePast");

            return;
        }

        IsBusy = true;
        Message = null;
        try
        {
            var placeId = PlaceIndex > 0 && PlaceIndex < _placeIds.Count ? _placeIds[PlaceIndex] : null;
            var placeText = IsOtherPlace && !string.IsNullOrWhiteSpace(OtherPlace) ? OtherPlace.Trim() : null;
            await _offers.OfferAsync(_vehicleIds[VehicleIndex], start, end, placeId, placeText, CancellationToken.None);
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
