using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>The words about the cars of the school: their state, papers, services and journals.</summary>
internal static class FleetTexts
{
    /// <summary>Gives the name of a car, such as «Lada Vesta».</summary>
    /// <param name="vehicle">The car.</param>
    /// <returns>The text.</returns>
    public static string NameOf(VehicleItem? vehicle) =>
        string.Join(' ', new[] { vehicle?.Make, vehicle?.Model }.Where(part => !string.IsNullOrWhiteSpace(part)));

    /// <summary>Tells whether a car needs something from the office: papers, a service, a repair past its end or lessons to move.</summary>
    /// <param name="item">The car.</param>
    /// <param name="today">The current day.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool NeedsAttention(FleetVehicleItem item, DateOnly today) =>
        item.Papers?.Any(paper => paper.State != DueState.Fine) == true
        || item.Maintenance?.Any(work => work.State != DueState.Fine) == true
        || item.LessonsToMove > 0
        || IsLate(item, today);

    /// <summary>Gives the state of a car.</summary>
    /// <param name="item">The car.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The text and its tone.</returns>
    public static (string Text, StatusTone Tone) StatusOf(FleetVehicleItem item, DateOnly today)
    {
        if (item.Vehicle?.IsActive == false)
            return (AppTexts.Get("Fleet.Retired"), StatusTone.Neutral);

        if (IsLate(item, today))
            return (AppTexts.Format("Fleet.RepairLate", ShortDay(item.RepairUntil, today)), StatusTone.Danger);

        if (item.IsInRepair == true)
            return (AppTexts.Format("Fleet.RepairUntil", ShortDay(item.RepairUntil, today)), StatusTone.Warning);

        return item.RepairFrom is not null
            ? (AppTexts.Format("Fleet.RepairFrom", ShortDay(item.RepairFrom, today)), StatusTone.Accent)
            : (AppTexts.Get("Fleet.InWork"), StatusTone.Success);
    }

    /// <summary>Gives the most urgent thing about the papers of a car in one line.</summary>
    /// <param name="item">The car.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The text and its tone.</returns>
    public static (string Text, StatusTone Tone) PapersOf(FleetVehicleItem item, DateOnly today)
    {
        if (item.Papers is not { Count: > 0 } papers)
            return (AppTexts.Get("Fleet.NoPapers"), StatusTone.Neutral);

        var urgent = papers.Where(paper => paper.State != DueState.Fine).MaxBy(paper => paper.State);

        return urgent is null
            ? (AppTexts.Get("Fleet.PapersFine"), StatusTone.Neutral)
            : (PaperLine(urgent, today), ToneOf(urgent.State));
    }

    /// <summary>Gives a paper with its term, such as «ОСАГО до 21 января».</summary>
    /// <param name="paper">The paper.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The text.</returns>
    public static string PaperLine(VehiclePaperItem paper, DateOnly today) => paper.State == DueState.Overdue
        ? AppTexts.Format("Fleet.PaperEnded", paper.KindName ?? string.Empty, DayTexts.Of(paper.ValidUntil, today))
        : AppTexts.Format("Fleet.PaperUntil", paper.KindName ?? string.Empty, DayTexts.Of(paper.ValidUntil, today));

    /// <summary>Gives the term of a paper with how long is left, such as «до 21 января · осталось 8 дней».</summary>
    /// <param name="paper">The paper.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The text.</returns>
    public static string TermOf(VehiclePaperItem paper, DateOnly today)
    {
        if (PathTexts.DayOf(paper.ValidUntil) is not { } until)
            return AppTexts.Get("Fleet.NoTerm");

        var day = DayTexts.Of(until, today);

        return paper.State switch
        {
            DueState.Overdue => AppTexts.Format("Fleet.Ended", day),
            DueState.Soon when until == today => AppTexts.Get("Fleet.LastDay"),
            DueState.Soon => AppTexts.Format("Fleet.UntilLeft", day, AppCounts.Days(until.DayNumber - today.DayNumber)),
            _ => AppTexts.Format("Fleet.Until", day)
        };
    }

    /// <summary>Gives what is left to a service, such as «через 1 790 км или 14 июня».</summary>
    /// <param name="work">The service.</param>
    /// <param name="odometerKm">The mileage of the car, if known.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The text.</returns>
    public static string LeftOf(MaintenanceItem work, int? odometerKm, DateOnly today)
    {
        var day = PathTexts.DayOf(work.NextOn);
        if (work.NextKm is { } next && odometerKm is { } odometer)
        {
            var left = next - odometer;
            if (left < 0)
                return AppTexts.Format("Fleet.LateKm", Distance(-left));

            return day is null
                ? AppTexts.Format("Fleet.InKm", Distance(left))
                : AppTexts.Format("Fleet.InKmOr", Distance(left), DayTexts.Of(day.Value, today));
        }

        if (day is not { } term)
            return work.NextKm is { } nextKm ? AppTexts.Format("Fleet.AtKm", Distance(nextKm)) : string.Empty;

        return term < today ? AppTexts.Format("Fleet.Ended", DayTexts.Of(term, today)) : AppTexts.Format("Fleet.Until", DayTexts.Of(term, today));
    }

    /// <summary>Gives how much of the way to a service has passed, by the distance or the days, whichever is more.</summary>
    /// <param name="work">The service.</param>
    /// <param name="odometerKm">The mileage of the car, if known.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The share, from 0 to 1.</returns>
    public static double ShareOf(MaintenanceItem work, int? odometerKm, DateOnly today)
    {
        var byKm = work is { EveryKm: > 0, LastDoneKm: { } lastKm } && odometerKm is { } odometer
            ? (odometer - lastKm) / (double)work.EveryKm.Value
            : 0;
        var byDays = PathTexts.DayOf(work.LastDoneOn) is { } last && PathTexts.DayOf(work.NextOn) is { } next && next > last
            ? (today.DayNumber - last.DayNumber) / (double)(next.DayNumber - last.DayNumber)
            : 0;

        return Math.Clamp(Math.Max(byKm, byDays), 0, 1);
    }

    /// <summary>Gives a distance such as «48 210 км».</summary>
    /// <param name="km">The kilometres.</param>
    /// <returns>The text.</returns>
    public static string Distance(int km) => AppTexts.Format("Fleet.Km", km.ToString("#,0", CultureInfo.CurrentCulture));

    /// <summary>Gives the name of what happened to a car.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The text.</returns>
    public static string EventName(VehicleEventKind? kind) => kind switch
    {
        VehicleEventKind.Maintenance => AppTexts.Get("VehicleEvent.Maintenance"),
        VehicleEventKind.Repair => AppTexts.Get("VehicleEvent.Repair"),
        VehicleEventKind.Accident => AppTexts.Get("VehicleEvent.Accident"),
        VehicleEventKind.Tyres => AppTexts.Get("VehicleEvent.Tyres"),
        _ => AppTexts.Get("VehicleEvent.Other")
    };

    /// <summary>Gives the icon of what happened to a car.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The icon and its tone.</returns>
    public static (string Icon, StatusTone Tone) IconOf(VehicleEventKind? kind) => kind switch
    {
        VehicleEventKind.Maintenance => ("clipboard-check", StatusTone.Success),
        VehicleEventKind.Repair => ("wrench", StatusTone.Warning),
        VehicleEventKind.Accident => ("triangle-alert", StatusTone.Danger),
        VehicleEventKind.Tyres => ("circle-dot", StatusTone.Accent),
        _ => ("file-text", StatusTone.Neutral)
    };

    /// <summary>Gives the tone of a term.</summary>
    /// <param name="state">How near the term is.</param>
    /// <returns>The tone.</returns>
    public static StatusTone ToneOf(DueState? state) => state switch
    {
        DueState.Overdue => StatusTone.Danger,
        DueState.Soon => StatusTone.Warning,
        _ => StatusTone.Neutral
    };

    // A repair that should have ended by now.
    private static bool IsLate(FleetVehicleItem item, DateOnly today) =>
        item.IsInRepair == true && PathTexts.DayOf(item.RepairUntil) is { } until && until < today;

    private static string ShortDay(Date? day, DateOnly today) => PathTexts.Short(PathTexts.DayOf(day), today);
}
