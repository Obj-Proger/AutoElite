using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The state of the list of the cars: all of them or those that need something. The office sees the cars of its part of
/// the school, an instructor their own ones.
/// </summary>
public sealed class VehiclesViewModel : ViewModel
{
    private readonly FleetBook _fleet;
    private readonly UserSession _session;
    private readonly TimeProvider _timeProvider;
    private IReadOnlyList<VehicleEntry> _read = [];
    private bool _onlyAttention;

    /// <summary>Initializes a new instance of the <see cref="VehiclesViewModel"/> class.</summary>
    /// <param name="fleet">The cars of the school.</param>
    /// <param name="session">The session of the user.</param>
    /// <param name="timeProvider">The clock.</param>
    public VehiclesViewModel(FleetBook fleet, UserSession session, TimeProvider timeProvider)
    {
        _fleet = fleet;
        _session = session;
        _timeProvider = timeProvider;
        Choices =
        [
            new ChoiceEntry { Name = AppTexts.Get("Vehicles.All"), ChooseCommand = new Command(() => Choose(false)), IsChosen = true },
            new ChoiceEntry { Name = AppTexts.Get("Vehicles.Attention"), ChooseCommand = new Command(() => Choose(true)) }
        ];
    }

    /// <summary>Gets the choice between all cars and those that need something.</summary>
    public IReadOnlyList<ChoiceEntry> Choices { get; }

    /// <summary>Gets the cars shown.</summary>
    public IReadOnlyList<VehicleEntry> Items
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets the text of the empty list, or <see langword="null"/>.</summary>
    public string? EmptyText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets why the list is not the current one, or <see langword="null"/>.</summary>
    public string? Notice
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Reads the cars.</summary>
    /// <returns>A task that completes when they are shown.</returns>
    public async Task LoadAsync()
    {
        try
        {
            var profile = (await _session.GetProfileAsync(CancellationToken.None)).Value;
            var isOffice = profile.Roles?.Any(role => role is UserRole.Administrator or UserRole.Manager) == true;
            var fleet = await _fleet.ReadAsync(CancellationToken.None);
            var today = _timeProvider.Today();
            _read =
            [
                .. fleet.Value
                    .Where(item => item.Vehicle?.Id is not null && (isOffice || item.InstructorId == profile.Id))
                    .Select(item => EntryOf(item, today))
            ];
            Notice = fleet.IsFromCache
                ? AppTexts.Format("Fleet.Offline", fleet.SavedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
            Show();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private static VehicleEntry EntryOf(FleetVehicleItem item, DateOnly today)
    {
        var vehicleId = item.Vehicle!.Id!.Value;
        var (status, statusTone) = FleetTexts.StatusOf(item, today);
        var (papers, papersTone) = FleetTexts.PapersOf(item, today);
        var service = item.Maintenance?.Where(work => work.State != DueState.Fine).MaxBy(work => work.State);

        return new VehicleEntry
        {
            Name = FleetTexts.NameOf(item.Vehicle),
            Plate = item.Vehicle.Plate ?? string.Empty,
            Details = LessonTexts.DetailsOf(
                item.InstructorName is { } instructor ? PracticeTexts.ShortName(instructor) : AppTexts.Get("Fleet.NoInstructor"),
                item.OdometerKm is { } km ? FleetTexts.Distance(km) : null),
            Status = status,
            StatusTone = statusTone,
            Papers = papers,
            PapersTone = papersTone,
            Service = service is null ? null : $"{service.WorkName}: {FleetTexts.LeftOf(service, item.OdometerKm, today)}",
            ServiceTone = FleetTexts.ToneOf(service?.State),
            NeedsAttention = FleetTexts.NeedsAttention(item, today),
            OpenCommand = new Command(async () => await Routes.OpenAsync(
                Routes.Vehicle, new Dictionary<string, object> { [VehicleViewModel.VehicleParameter] = vehicleId }))
        };
    }

    private void Choose(bool onlyAttention)
    {
        _onlyAttention = onlyAttention;
        (Choices[0].IsChosen, Choices[1].IsChosen) = (!onlyAttention, onlyAttention);
        Show();
    }

    private void Show()
    {
        Choices[0].Count = _read.Count.ToString(CultureInfo.CurrentCulture);
        Choices[1].Count = _read.Count(entry => entry.NeedsAttention).ToString(CultureInfo.CurrentCulture);
        Items = _onlyAttention ? [.. _read.Where(entry => entry.NeedsAttention)] : _read;
        EmptyText = Items.Count > 0 ? null : _onlyAttention ? AppTexts.Get("Vehicles.NoAttention") : AppTexts.Get("Vehicles.None");
    }
}
