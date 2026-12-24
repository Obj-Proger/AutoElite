using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Web.Common;
using AutoElite.Web.Paths;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Fleet;

/// <summary>A line of a list or a card with the tone it stands out in.</summary>
/// <param name="Text">The words.</param>
/// <param name="State">How urgent it is.</param>
public sealed record DueLine(string Text, DueState State);

/// <summary>The words of the cars in the list and on their cards: what needs attention, the services and the journal.</summary>
public static class FleetTexts
{
    /// <summary>Gives the make and the model of a car.</summary>
    /// <param name="vehicle">The car.</param>
    /// <returns>The name.</returns>
    public static string NameOf(VehicleItem? vehicle) =>
        string.Join(' ', new[] { vehicle?.Make, vehicle?.Model }.Where(part => !string.IsNullOrWhiteSpace(part)));

    /// <summary>Tells whether something about a car in work waits for the office: a paper, a service, a repair or lessons to move.</summary>
    /// <param name="item">The car.</param>
    /// <param name="today">The current day.</param>
    /// <returns><see langword="true"/> if it needs attention.</returns>
    public static bool NeedsAttention(FleetVehicleItem item, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(item);

        return item.Vehicle?.IsActive != false
            && (HasUrgentPapers(item) || item.Maintenance?.Any(work => work.State != DueState.Fine) == true
                || item.LessonsToMove > 0 || IsLate(item, today));
    }

    /// <summary>Tells whether a paper of a car has ended or ends soon.</summary>
    /// <param name="item">The car.</param>
    /// <returns><see langword="true"/> if one has or does.</returns>
    public static bool HasUrgentPapers(FleetVehicleItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return item.Papers?.Any(paper => paper.State != DueState.Fine) == true;
    }

    /// <summary>Tells whether a service of a car is overdue.</summary>
    /// <param name="item">The car.</param>
    /// <returns><see langword="true"/> if one is.</returns>
    public static bool HasOverdueService(FleetVehicleItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return item.Maintenance?.Any(work => work.State == DueState.Overdue) == true;
    }

    /// <summary>Tells whether a car was to be back from repair before today.</summary>
    /// <param name="item">The car.</param>
    /// <param name="today">The current day.</param>
    /// <returns><see langword="true"/> if it is late.</returns>
    public static bool IsLate(FleetVehicleItem item, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(item);

        return item.IsInRepair == true && PathTexts.DayOf(item.RepairUntil) is { } until && until < today;
    }

    /// <summary>Gives the state of a car for its badge, such as "in repair until 20 January".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="item">The car.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The words and the class of the badge.</returns>
    public static (string Text, string Tone) StatusOf(this IStringLocalizer<WebTexts> L, FleetVehicleItem item, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(item);

        if (item.Vehicle?.IsActive == false)
            return (L["Vehicles.Retired"], "muted");

        if (IsLate(item, today))
            return (Format(L["Fleet.RepairLate"], Days.Of(item.RepairUntil, today)), "danger");

        if (item.IsInRepair == true)
            return (Format(L["Fleet.InRepairUntil"], Days.Of(item.RepairUntil, today)), "warning");

        return item.RepairFrom is not null
            ? (Format(L["Fleet.RepairFrom"], Days.Of(item.RepairFrom, today)), "accent")
            : (L["Fleet.InWork"], "success");
    }

    /// <summary>Gives the most urgent paper of a car, or that they are in order.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="item">The car.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The line.</returns>
    public static DueLine PapersLine(this IStringLocalizer<WebTexts> L, FleetVehicleItem item, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(item);

        if (item.Papers is not { Count: > 0 } papers)
            return new DueLine(L["Papers.NoneShort"], DueState.Fine);

        var urgent = papers.Where(paper => paper.State != DueState.Fine).Select(PaperView.Of).OrderByDescending(paper => paper.State).FirstOrDefault();

        return urgent is null
            ? new DueLine(L["Papers.InOrder"], DueState.Fine)
            : new DueLine(L.PaperLine(urgent, today), urgent.State);
    }

    /// <summary>Gives the most urgent service of a car, such as "Service in 1,790 km".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="item">The car.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The line.</returns>
    public static DueLine ServiceLine(this IStringLocalizer<WebTexts> L, FleetVehicleItem item, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(item);

        if (item.Maintenance is not { Count: > 0 } works)
            return new DueLine(L["Fleet.NoPlan"], DueState.Fine);

        // The API gives the most urgent first; among equal ones the one that has less of its term left comes first.
        var work = works.OrderByDescending(entry => entry.State).ThenByDescending(entry => ShareOf(entry, item.OdometerKm, today)).First();
        var left = LeftOf(work, item.OdometerKm);
        var isByDistance = left is not null && (work.NextOn is null || ShareByKm(work, item.OdometerKm) >= ShareByDays(work, today));
        var text = isByDistance
            ? left < 0 ? Format(L["Fleet.WorkLateKm"], work.WorkName, Km(-left!.Value)) : Format(L["Fleet.WorkInKm"], work.WorkName, Km(left!.Value))
            : PathTexts.DayOf(work.NextOn) is { } day && day < today
                ? Format(L["Fleet.WorkLateDay"], work.WorkName, Days.Of(day, today))
                : work.NextOn is null ? work.WorkName ?? string.Empty : Format(L["Fleet.WorkByDay"], work.WorkName, Days.Of(work.NextOn, today));

        return new DueLine(text, work.State ?? DueState.Fine);
    }

    /// <summary>Gives how much of the term of a service has passed, in percent, by whichever of the distance and the time is closer.</summary>
    /// <param name="work">The service.</param>
    /// <param name="odometerKm">The mileage of the car.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The share from 0 to 100.</returns>
    public static int ShareOf(MaintenanceItem work, int? odometerKm, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(work);

        return (int)Math.Round(Math.Clamp(Math.Max(ShareByKm(work, odometerKm), ShareByDays(work, today)), 0, 1) * 100);
    }

    /// <summary>Gives how many kilometres are left to a service, negative once it is overdue.</summary>
    /// <param name="work">The service.</param>
    /// <param name="odometerKm">The mileage of the car.</param>
    /// <returns>The distance, or <see langword="null"/> if it does not count or the mileage is not known.</returns>
    public static int? LeftOf(MaintenanceItem work, int? odometerKm)
    {
        ArgumentNullException.ThrowIfNull(work);

        return work.NextKm is { } next && odometerKm is { } odometer ? next - odometer : null;
    }

    /// <summary>Gives a distance with groups of digits, such as "48 210 km".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="km">The distance.</param>
    /// <returns>The words.</returns>
    public static string Distance(this IStringLocalizer<WebTexts> L, int km)
    {
        ArgumentNullException.ThrowIfNull(L);

        return Format(L["Fleet.Km"], Km(km));
    }

    /// <summary>Gives the name of what an entry of the journal is about.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="kind">The kind of the entry.</param>
    /// <returns>The name.</returns>
    public static string EventName(this IStringLocalizer<WebTexts> L, VehicleEventKind? kind)
    {
        ArgumentNullException.ThrowIfNull(L);

        return kind switch
        {
            VehicleEventKind.Maintenance => L["VehicleEvent.Maintenance"],
            VehicleEventKind.Repair => L["VehicleEvent.Repair"],
            VehicleEventKind.Accident => L["VehicleEvent.Accident"],
            VehicleEventKind.Tyres => L["VehicleEvent.Tyres"],
            _ => L["VehicleEvent.Other"]
        };
    }

    /// <summary>Gives the icon and the tone of an entry of the journal.</summary>
    /// <param name="kind">The kind of the entry.</param>
    /// <returns>The name of the icon and the class of its tile.</returns>
    public static (string Icon, string Tone) IconOf(VehicleEventKind? kind) => kind switch
    {
        VehicleEventKind.Maintenance => ("clipboard-check", "success"),
        VehicleEventKind.Repair => ("wrench", "warning"),
        VehicleEventKind.Accident => ("triangle-alert", "danger"),
        VehicleEventKind.Tyres => ("circle-dot", "accent"),
        _ => ("file-text", string.Empty)
    };

    private static double ShareByKm(MaintenanceItem work, int? odometerKm) =>
        work is { EveryKm: > 0, LastDoneKm: { } last } && odometerKm is { } odometer ? (odometer - last) / (double)work.EveryKm.Value : 0;

    private static double ShareByDays(MaintenanceItem work, DateOnly today) =>
        PathTexts.DayOf(work.LastDoneOn) is { } last && PathTexts.DayOf(work.NextOn) is { } next && next > last
            ? (today.DayNumber - last.DayNumber) / (double)(next.DayNumber - last.DayNumber)
            : 0;

    private static string Km(int km) => km.ToString("#,0", CultureInfo.CurrentCulture);

    private static string Format(string text, params object?[] values) => string.Format(CultureInfo.CurrentCulture, text, values);
}
