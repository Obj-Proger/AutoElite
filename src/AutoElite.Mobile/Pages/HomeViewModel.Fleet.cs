using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>The cars and the lessons to move on the page of the day: what needs attention, and the car of an instructor.</summary>
public sealed partial class HomeViewModel
{
    // The only car of an instructor, which opens at once.
    private Guid? _ownVehicleId;

    /// <summary>Gets a value indicating whether the cars are shown: always to the office, and to an instructor with a car.</summary>
    public bool HasVehicles
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the title of the cars: all of them for the office, the own one for an instructor.</summary>
    public string VehiclesTitle
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets what the cars need.</summary>
    public string VehiclesSummary
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets how many cars need something, or <see langword="null"/>.</summary>
    public string? VehiclesCount
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the tone of the cars: a warning when one needs something.</summary>
    public StatusTone VehiclesTone
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets how many lessons need another car, instructor or time.</summary>
    public string? ToMoveCount
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasToMove));
        }
    }

    /// <summary>Gets a value indicating whether there are lessons to move.</summary>
    public bool HasToMove => ToMoveCount is not null;

    /// <summary>Gets the command that opens the cars, or the only car of an instructor.</summary>
    public Command OpenVehiclesCommand { get; }

    /// <summary>Gets the command that opens the lessons to move.</summary>
    public Command OpenToMoveCommand { get; }

    // Shows what the cars need; without a network the last answer is shown.
    private async Task CountVehiclesAsync(Guid? userId)
    {
        try
        {
            var today = _timeProvider.Today();
            var fleet = (await _fleet.ReadAsync(CancellationToken.None)).Value
                .Where(item => item.Vehicle?.Id is not null && (IsManager || item.InstructorId == userId))
                .ToList();
            HasVehicles = fleet.Count > 0;
            var attention = fleet.Where(item => FleetTexts.NeedsAttention(item, today)).ToList();
            VehiclesTone = attention.Count > 0 ? StatusTone.Warning : StatusTone.Neutral;
            _ownVehicleId = !IsManager && fleet.Count == 1 ? fleet[0].Vehicle!.Id : null;
            if (_ownVehicleId is not null)
            {
                VehiclesTitle = AppTexts.Get("Home.MyVehicle");
                VehiclesSummary = LessonTexts.DetailsOf(FleetTexts.NameOf(fleet[0].Vehicle), fleet[0].Vehicle!.Plate, NeedOf(fleet[0], today));
                VehiclesCount = null;
            }
            else
            {
                VehiclesTitle = AppTexts.Get("Vehicles.Title");
                VehiclesSummary = attention.Count > 0 ? AppTexts.Get("Home.VehiclesNeed") : AppTexts.Get("Home.VehiclesFine");
                VehiclesCount = attention.Count > 0 ? attention.Count.ToString(CultureInfo.CurrentCulture) : null;
            }
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The cars are shown once they can be read.
        }
    }

    // The most urgent thing about a car, or nothing.
    private static string? NeedOf(FleetVehicleItem item, DateOnly today)
    {
        if (item.IsInRepair == true)
            return FleetTexts.StatusOf(item, today).Text;

        if (item.Papers?.Exists(paper => paper.State != DueState.Fine) == true)
            return FleetTexts.PapersOf(item, today).Text;

        return item.Maintenance?.Where(work => work.State != DueState.Fine).MaxBy(work => work.State) is { } service
            ? $"{service.WorkName} {FleetTexts.LeftOf(service, item.OdometerKm, today)}"
            : null;
    }

    private async Task CountToMoveAsync()
    {
        try
        {
            var count = (await _replacements.ReadAsync(CancellationToken.None)).Value.Count;
            ToMoveCount = count > 0 ? count.ToString(CultureInfo.CurrentCulture) : null;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The lessons to move are shown once they can be read.
        }
    }

    private Task OpenVehiclesAsync() => _ownVehicleId is { } vehicleId
        ? Routes.OpenAsync(Routes.Vehicle, new Dictionary<string, object> { [VehicleViewModel.VehicleParameter] = vehicleId })
        : Routes.OpenAsync(Routes.Vehicles);
}
