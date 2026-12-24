using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The typical week of a driving instructor: how long a lesson is, the vehicle, the place and the start times of each
/// day. The windows then open by themselves every night for as long ahead as the school takes bookings. Before it is
/// saved the page tells how many windows open now and which stay closed, and why. It needs the network.
/// </summary>
public sealed class TypicalWeekViewModel : ViewModel
{
    // The skipped windows named one by one; the rest are only counted.
    private const int NamedSkipped = 3;

    private static readonly TimeSpan _firstStart = TimeSpan.FromHours(9);
    private static readonly TimeSpan _break = TimeSpan.FromMinutes(30);

    private readonly PracticeBook _practice;
    private readonly SlotOffers _offers;
    private List<int> _lengths = [45, 60, 90, 120, 180];
    private IReadOnlyList<Guid> _vehicleIds = [];
    private IReadOnlyList<Guid?> _placeIds = [];
    private int _asked;

    /// <summary>Initializes a new instance of the <see cref="TypicalWeekViewModel"/> class.</summary>
    /// <param name="practice">The typical week.</param>
    /// <param name="offers">The vehicles and the places to choose from.</param>
    public TypicalWeekViewModel(PracticeBook practice, SlotOffers offers)
    {
        _practice = practice;
        _offers = offers;
        Days = [.. PracticeTexts.WeekDays.Select(day => new TypicalDay(day, this))];
        ShowLengths(90);
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy && IsLoaded);
    }

    /// <summary>Gets the days of the week with their windows.</summary>
    public IReadOnlyList<TypicalDay> Days { get; }

    /// <summary>Gets the lengths a lesson can have.</summary>
    public IReadOnlyList<string> Lengths
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets or sets the length, by its position.</summary>
    public int LengthIndex
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                Preview();
        }
    }

    /// <summary>Gets the vehicles in service.</summary>
    public IReadOnlyList<string> Vehicles
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets or sets the vehicle, by its position.</summary>
    public int VehicleIndex
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                Preview();
        }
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

    /// <summary>Gets or sets a value indicating whether the windows open by themselves every night.</summary>
    public bool OpensAutomatically
    {
        get;
        set => SetProperty(ref field, value);
    } = true;

    /// <summary>Gets what saving the week opens now, or <see langword="null"/>.</summary>
    public string? PreviewText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets what is wrong, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the text of the button that saves the week.</summary>
    public string SaveText
    {
        get;
        private set => SetProperty(ref field, value);
    } = AppTexts.Get("TypicalWeek.Save");

    /// <summary>Gets a value indicating whether the week was read; until then the page does not show empty days.</summary>
    public bool IsLoaded
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the page reads or saves.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                SaveCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that saves the week and opens its windows.</summary>
    public Command SaveCommand { get; }

    private int Minutes => _lengths[Math.Clamp(LengthIndex, 0, _lengths.Count - 1)];

    /// <summary>Reads the week as it is saved, or starts an empty one.</summary>
    /// <returns>A task that completes when the page shows it.</returns>
    public async Task LoadAsync()
    {
        if (IsLoaded)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            var week = await _practice.ReadTypicalWeekAsync(CancellationToken.None);
            List<VehicleItem> vehicles =
            [
                .. (await _offers.ReadVehiclesAsync(CancellationToken.None)).Value.Where(vehicle => vehicle.Id is not null)
            ];
            List<PlaceItem> places = [.. (await _offers.ReadPlacesAsync(CancellationToken.None)).Value.Where(place => place.Id is not null)];
            _vehicleIds = [.. vehicles.Select(vehicle => vehicle.Id!.Value)];
            Vehicles = [.. vehicles.Select(OfferSlotViewModel.VehicleName)];
            VehicleIndex = week?.VehicleId is { } vehicleId
                ? vehicles.FindIndex(vehicle => vehicle.Id == vehicleId)
                : vehicles.Count == 1 ? 0 : -1;
            _placeIds = [null, .. places.Select(place => place.Id)];
            Places = [AppTexts.Get("OfferSlot.NoPlace"), .. places.Select(place => place.Name ?? string.Empty), AppTexts.Get("OfferSlot.OtherPlace")];
            OtherPlace = week?.PlaceText ?? string.Empty;
            PlaceIndex = week?.PlaceId is { } placeId
                ? Math.Max(0, places.FindIndex(place => place.Id == placeId) + 1)
                : OtherPlace.Length > 0 ? _placeIds.Count : 0;
            ShowLengths(week?.LessonMinutes ?? 90);
            OpensAutomatically = week?.OpensAutomatically ?? true;
            foreach (var day in Days)
            {
                day.Show((week?.Windows ?? [])
                    .Where(window => window?.Day == day.Day && window.Start is not null)
                    .Select(window => new TimeSpan(window!.Start!.Value.Hour, window.Start.Value.Minute, 0)));
            }

            IsLoaded = true;
            Preview();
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

    /// <summary>Gives the start offered for one more window of a day: after the last one with a break, or in the morning.</summary>
    /// <param name="starts">The starts of the day.</param>
    /// <returns>The start.</returns>
    internal TimeSpan NextStart(IReadOnlyList<TimeSpan> starts)
    {
        var next = starts.Count == 0 ? _firstStart : starts[^1] + TimeSpan.FromMinutes(Minutes) + _break;

        return next < TimeSpan.FromDays(1) ? next : _firstStart;
    }

    /// <summary>Tells whether one more window fits between those of a day: they never overlap.</summary>
    /// <param name="starts">The starts of the day.</param>
    /// <param name="start">The start of the new window.</param>
    /// <returns><see langword="true"/> if it fits; otherwise the page tells that it does not.</returns>
    internal bool Fits(IReadOnlyList<TimeSpan> starts, TimeSpan start)
    {
        var fits = starts.All(other => Math.Abs((other - start).TotalMinutes) >= Minutes);
        Message = fits ? null : AppTexts.Get("TypicalWeek.Overlap");

        return fits;
    }

    /// <summary>Puts the windows of a day into every other day chosen by the instructor.</summary>
    /// <param name="source">The day to copy.</param>
    /// <returns>A task that completes when the days are filled.</returns>
    internal async Task CopyAsync(TypicalDay source)
    {
        var working = AppTexts.Get("TypicalWeek.ToWorkingDays");
        var every = AppTexts.Get("TypicalWeek.ToEveryDay");
        List<TypicalDay> others = [.. Days.Where(day => day != source)];
        var choice = await Shell.Current.DisplayActionSheetAsync(
            AppTexts.Format("TypicalWeek.CopyOf", source.Name), AppTexts.Get("Common.Cancel"), null, [working, every, .. others.Select(day => day.Name)]);
        List<TypicalDay> targets = choice == working
            ? [.. others.Where(day => day.Day is not (DayOfWeekObject.Saturday or DayOfWeekObject.Sunday))]
            : choice == every ? others : [.. others.Where(day => day.Name == choice)];
        foreach (var day in targets)
            day.Show(source.Starts);

        if (targets.Count > 0)
            Preview();
    }

    /// <summary>Asks what the week as entered would open; only the answer to the latest question is shown.</summary>
    internal async void Preview()
    {
        var asked = ++_asked;
        PreviewText = null;
        SaveText = AppTexts.Get("TypicalWeek.Save");
        if (!IsLoaded || VehicleIndex < 0 || Days.All(day => day.Starts.Count == 0))
            return;

        try
        {
            var preview = await _practice.PreviewTypicalWeekAsync(Input(), CancellationToken.None);
            if (asked != _asked || preview is null)
                return;

            PreviewText = TextOf(preview);
            if (preview.ToOpen is > 0)
                SaveText = AppTexts.Get("TypicalWeek.SaveAndOpen");
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            if (asked == _asked)
                Message = ProblemTexts.Of(exception);
        }
    }

    private static string TextOf(TypicalWeekPreview preview)
    {
        var (first, last) = (DayText(preview.FirstDay), DayText(preview.LastDay));
        List<string> parts =
        [
            preview.ToOpen is > 0 and var count
                ? AppTexts.Format("TypicalWeek.WillOpen", AppCounts.Windows(count), first, last)
                : AppTexts.Format("TypicalWeek.NothingToOpen", first, last)
        ];
        if (preview.AlreadyOpen is > 0 and var open)
            parts.Add(AppTexts.Format("TypicalWeek.AlreadyOpen", open));

        if (preview.Skipped is { Count: > 0 } skipped)
        {
            var named = string.Join(", ", skipped.OfType<SkippedWindowItem>().Take(NamedSkipped).Select(SkippedText));
            parts.Add(AppTexts.Format("TypicalWeek.Skipped", skipped.Count, skipped.Count > NamedSkipped ? named + "…" : named));
        }

        return string.Join(' ', parts);
    }

    private static string SkippedText(SkippedWindowItem window)
    {
        var start = window.StartUtc?.ToLocalTime().ToString("ddd d MMM, HH:mm", CultureInfo.CurrentCulture);
        var reason = window.Reason switch
        {
            WindowSkipReason.DayOff => AppTexts.Get("TypicalWeek.SkippedDayOff"),
            WindowSkipReason.Withdrawn => AppTexts.Get("TypicalWeek.SkippedWithdrawn"),
            _ => AppTexts.Get("TypicalWeek.SkippedBusy")
        };

        return $"{start} {reason}";
    }

    private static string DayText(Date? day) => day is { } value ? value.DateTime.ToString("d MMMM", CultureInfo.CurrentCulture) : string.Empty;

    private void ShowLengths(int minutes)
    {
        _lengths = [.. _lengths.Append(minutes).Distinct().Order()];
        Lengths = [.. _lengths.Select(length => TodayCards.DurationOf(TimeSpan.FromMinutes(length)))];
        LengthIndex = _lengths.IndexOf(minutes);
    }

    private TypicalWeekInput Input() => new()
    {
        LessonMinutes = Minutes,
        VehicleId = _vehicleIds[VehicleIndex],
        PlaceId = PlaceIndex > 0 && PlaceIndex < _placeIds.Count ? _placeIds[PlaceIndex] : null,
        PlaceText = IsOtherPlace && !string.IsNullOrWhiteSpace(OtherPlace) ? OtherPlace.Trim() : null,
        OpensAutomatically = OpensAutomatically,
        Windows =
        [
            .. Days.SelectMany(day => day.Starts.Select(start => new WeeklyWindowItem
            {
                Day = day.Day,
                Start = new Time(start.Hours, start.Minutes, 0)
            }))
        ]
    };

    private async Task SaveAsync()
    {
        if (VehicleIndex < 0)
        {
            Message = AppTexts.Get("OfferSlot.ChooseVehicle");

            return;
        }

        IsBusy = true;
        Message = null;
        try
        {
            await _practice.SaveTypicalWeekAsync(Input(), CancellationToken.None);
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
