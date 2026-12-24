using System.Globalization;
using AutoElite.Application.Lists;
using AutoElite.Application.Settings;
using AutoElite.Application.StaffTasks;

namespace AutoElite.Application.Staff;

/// <summary>
/// Works out what the pages of the staff show as of today. Papers and the reasons of absences are shown to administrators
/// and to the staff member only.
/// </summary>
internal sealed class StaffViews(
    IListItemQueries listQueries,
    StaffAccess access,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    TimeProvider timeProvider)
{
    private Dictionary<Guid, string>? _names;

    /// <summary>Makes the row of a member of the staff.</summary>
    /// <param name="row">What the database keeps about them.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<StaffItem> ToItemAsync(StaffRow row, CancellationToken cancellationToken)
    {
        var person = row.Person;
        var rules = (await settingsProvider.GetAsync(cancellationToken)).StaffRules;
        var today = await localTimes.TodayAsync(timeProvider.GetUtcNow().UtcDateTime, person.BranchId, cancellationToken);
        var absence = row.Absences
            .Where(item => item.Absence.IsOpen && item.Absence.Until >= today)
            .OrderBy(item => item.Absence.From)
            .FirstOrDefault();
        var calendar = Calendar(
            row, rules.ExpiredLicenceClosesWindows, await localTimes.GetTimeZoneAsync(person.BranchId, cancellationToken));
        var maySee = access.MaySeeDetails(person.Id);

        return new StaffItem(
            person.Id,
            $"{person.LastName} {person.FirstName} {person.MiddleName}".TrimEnd(),
            person.PhotoDocumentId,
            person.Phone,
            person.Email,
            person.BranchId,
            person.BranchName,
            person.IsActive,
            [.. person.Roles.Where(StaffTaskRoles.Staff.Contains).Order()],
            absence is null ? null : ToItem(absence),
            absence?.Absence.IsAwayOn(today) == true,
            maySee ? [.. (await PapersAsync(row, today, rules, cancellationToken)).Where(paper => paper.IsCurrent)] : [],
            maySee && row.Papers.Count == 0 && person.Roles.Any(rules.RolesWithPapers.Contains),
            row.OpenTasks,
            row.BookedStartsUtc.Count(start => calendar.ObstacleAt(start) is not null));
    }

    /// <summary>Gets the papers a later one of the same kind has replaced, the latest first.</summary>
    /// <param name="row">What the database keeps about the staff member.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<IReadOnlyList<StaffPaperItem>> PastPapersAsync(StaffRow row, CancellationToken cancellationToken)
    {
        if (!access.MaySeeDetails(row.Person.Id))
            return [];

        var rules = (await settingsProvider.GetAsync(cancellationToken)).StaffRules;
        var today = await localTimes.TodayAsync(timeProvider.GetUtcNow().UtcDateTime, row.Person.BranchId, cancellationToken);
        var papers = await PapersAsync(row, today, rules, cancellationToken);

        return [.. papers.Where(paper => !paper.IsCurrent).OrderByDescending(paper => paper.ValidUntil)];
    }

    /// <summary>Makes an absence as the reader may see it.</summary>
    /// <param name="row">The absence with the names.</param>
    public AbsenceItem ToItem(AbsenceRow row)
    {
        var absence = row.Absence;
        var maySee = access.MaySeeDetails(absence.UserId);

        return new AbsenceItem(
            absence.Id,
            absence.UserId,
            row.UserName,
            maySee ? absence.Kind : null,
            absence.From,
            absence.Until,
            maySee ? absence.Comment : null,
            absence.StandInId,
            row.StandInName,
            absence.Status,
            maySee ? absence.DecisionNote : null,
            maySee && absence.IsOpen);
    }

    /// <summary>Gets the days a member of the staff gives lessons on from what was read about them.</summary>
    /// <param name="row">What the database keeps about the staff member.</param>
    /// <param name="licenceCounts">Whether windows close when the driving licence ends.</param>
    /// <param name="timeZone">The time zone of their branch.</param>
    public static InstructorCalendar Calendar(StaffRow row, bool licenceCounts, TimeZoneInfo timeZone)
    {
        List<DateOnly?> terms =
        [
            .. row.Papers
                .Where(paper => licenceCounts && paper.Paper.KindId == BuiltInListItems.DrivingLicence.Id)
                .Select(paper => paper.Paper.ValidUntil)
        ];

        return new InstructorCalendar(
            row.Person.Id,
            row.Person.BranchId,
            $"{row.Person.LastName} {row.Person.FirstName} {row.Person.MiddleName}".TrimEnd(),
            [.. row.Absences.Select(absence => absence.Absence)],
            terms.Contains(null) ? null : terms.Max(),
            timeZone);
    }

    private async Task<List<StaffPaperItem>> PapersAsync(
        StaffRow row, DateOnly today, StaffRules rules, CancellationToken cancellationToken)
    {
        var names = await NamesAsync(cancellationToken);

        // The current paper of a kind is the one that lasts the longest; one without a term lasts for good.
        var current = row.Papers
            .GroupBy(paper => paper.Paper.KindId)
            .Select(ofKind => ofKind
                .OrderByDescending(paper => paper.Paper.ValidUntil ?? DateOnly.MaxValue)
                .ThenByDescending(paper => paper.Paper.Id)
                .First().Paper.Id)
            .ToHashSet();

        return
        [
            .. row.Papers
                .Select(paper => new StaffPaperItem(
                    paper.Paper.Id, paper.Paper.KindId, names.GetValueOrDefault(paper.Paper.KindId, string.Empty),
                    paper.Paper.Number, paper.Paper.ValidFrom, paper.Paper.ValidUntil, paper.Paper.Note,
                    TermPaper.StateOf(paper.Paper.ValidUntil, today, rules.PaperWarningDays),
                    current.Contains(paper.Paper.Id), paper.FileCount))
                .OrderBy(paper => paper.ValidUntil ?? DateOnly.MaxValue)
                .ThenBy(paper => paper.KindName, StringComparer.CurrentCulture)
        ];
    }

    private async Task<Dictionary<Guid, string>> NamesAsync(CancellationToken cancellationToken) =>
        _names ??= (await listQueries.GetItemsAsync(SchoolList.StaffPapers, cancellationToken))
            .ToDictionary(item => item.Item.Id, item => ListItemName.Of(item.Item).In(CultureInfo.CurrentUICulture));
}
