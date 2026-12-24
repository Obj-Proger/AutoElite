using System.Globalization;
using AutoElite.Application.Lists;
using AutoElite.Application.Settings;

namespace AutoElite.Application.Vehicles;

/// <summary>Works out what the pages of the fleet show: which papers are current and what is due, as of today.</summary>
internal sealed class FleetViews(
    IListItemQueries listQueries,
    VehicleAvailability availability,
    SchoolSettingsProvider settingsProvider)
{
    private Dictionary<Guid, string>? _names;

    /// <summary>Makes the row of a vehicle in the list of the fleet.</summary>
    /// <param name="row">What the database keeps about the vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<FleetVehicleItem> ToItemAsync(FleetRow row, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var calendar = await CalendarAsync(row, settings, cancellationToken);
        var papers = await PapersAsync(row, calendar.Today, settings.FleetRules, cancellationToken);
        var names = await NamesAsync(cancellationToken);
        var vehicle = row.Aggregate;

        return new FleetVehicleItem(
            row.Vehicle,
            vehicle.InstructorId,
            row.InstructorName,
            vehicle.OdometerKm,
            vehicle.OdometerAtUtc,
            vehicle.RepairFrom,
            vehicle.RepairUntil,
            vehicle.RepairReason,
            vehicle.IsInRepairOn(calendar.Today, calendar.Today),
            [.. papers.Where(paper => paper.IsCurrent)],
            [
                .. vehicle.MaintenanceRules
                    .Select(rule => new MaintenanceItem(
                        rule.WorkId, NameOf(names, rule.WorkId), rule.EveryKm, rule.EveryMonths, rule.LastDoneOn, rule.LastDoneKm,
                        rule.NextOn, rule.NextKm, rule.StateOn(vehicle.OdometerKm, calendar.Today, settings.FleetRules)))
                    .OrderByDescending(item => item.State)
                    .ThenBy(item => item.NextOn ?? DateOnly.MaxValue)
                    .ThenBy(item => item.WorkName, StringComparer.CurrentCulture)
            ],
            row.BookedStartsUtc.Count(start => calendar.ObstacleAt(start) is not null));
    }

    /// <summary>Gets the papers a later one of the same kind has replaced, the latest first.</summary>
    /// <param name="row">What the database keeps about the vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<IReadOnlyList<VehiclePaperItem>> PastPapersAsync(FleetRow row, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var calendar = await CalendarAsync(row, settings, cancellationToken);
        var papers = await PapersAsync(row, calendar.Today, settings.FleetRules, cancellationToken);

        return [.. papers.Where(paper => !paper.IsCurrent).OrderByDescending(paper => paper.ValidUntil)];
    }

    /// <summary>Makes the entries of a journal.</summary>
    /// <param name="rows">The entries read from the database.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<IReadOnlyList<VehicleEventItem>> JournalAsync(
        IReadOnlyList<VehicleEventRow> rows, CancellationToken cancellationToken)
    {
        var names = await NamesAsync(cancellationToken);

        return
        [
            .. rows.Select(row => new VehicleEventItem(
                row.Entry.Id,
                row.Entry.Kind,
                row.Entry.WorkId,
                row.Entry.WorkId is { } workId ? NameOf(names, workId) : null,
                row.Entry.HappenedOn,
                row.Entry.OdometerKm,
                row.Entry.Cost?.Amount,
                row.Entry.Cost?.Currency.Code,
                row.Entry.Comment,
                row.Entry.RecordedByUserId,
                row.RecordedByName,
                row.FileCount))
        ];
    }

    /// <summary>Gets the days a vehicle can be used on from what was read about it.</summary>
    /// <param name="row">What the database keeps about the vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<VehicleCalendar> CalendarAsync(FleetRow row, CancellationToken cancellationToken) =>
        await CalendarAsync(row, await settingsProvider.GetAsync(cancellationToken), cancellationToken);

    private Task<VehicleCalendar> CalendarAsync(FleetRow row, SchoolSettings settings, CancellationToken cancellationToken) =>
        availability.GetCalendarAsync(
            row.Aggregate, row.Papers.Select(paper => paper.Paper), settings.ExpiredInsuranceClosesWindows, cancellationToken);

    private async Task<List<VehiclePaperItem>> PapersAsync(
        FleetRow row, DateOnly today, FleetRules rules, CancellationToken cancellationToken)
    {
        var names = await NamesAsync(cancellationToken);

        // The current paper of a kind is the one that lasts the longest; one without a term lasts for good.
        var current = row.Papers
            .GroupBy(paper => paper.Paper.KindId)
            .Select(ofKind => ofKind.OrderByDescending(paper => Lasts(paper.Paper)).ThenByDescending(paper => paper.Paper.Id).First())
            .Select(paper => paper.Paper.Id)
            .ToHashSet();

        return
        [
            .. row.Papers
                .Select(paper => new VehiclePaperItem(
                    paper.Paper.Id, paper.Paper.KindId, NameOf(names, paper.Paper.KindId), paper.Paper.Number, paper.Paper.ValidFrom,
                    paper.Paper.ValidUntil, paper.Paper.Note, TermPaper.StateOf(paper.Paper.ValidUntil, today, rules.PaperWarningDays),
                    current.Contains(paper.Paper.Id), paper.FileCount))
                .OrderBy(paper => paper.ValidUntil ?? DateOnly.MaxValue)
                .ThenBy(paper => paper.KindName, StringComparer.CurrentCulture)
        ];
    }

    private static DateOnly Lasts(VehiclePaper paper) => paper.ValidUntil ?? DateOnly.MaxValue;

    private static string NameOf(Dictionary<Guid, string> names, Guid itemId) => names.GetValueOrDefault(itemId, string.Empty);

    private async Task<Dictionary<Guid, string>> NamesAsync(CancellationToken cancellationToken)
    {
        if (_names is null)
        {
            var papers = await listQueries.GetItemsAsync(SchoolList.VehiclePapers, cancellationToken);
            var works = await listQueries.GetItemsAsync(SchoolList.VehicleWorks, cancellationToken);
            _names = papers.Concat(works)
                .ToDictionary(item => item.Item.Id, item => ListItemName.Of(item.Item).In(CultureInfo.CurrentUICulture));
        }

        return _names;
    }
}
