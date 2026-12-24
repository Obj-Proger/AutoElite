using AutoElite.Application.Lists;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>Reads the school's lists without tracking.</summary>
internal sealed class ListItemQueries(AutoEliteDbContext dbContext) : IListItemQueries
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ListItemUsage>> GetItemsAsync(SchoolList list, CancellationToken cancellationToken = default)
    {
        var items = await dbContext.Set<ListItem>().AsNoTracking()
            .Where(item => item.List == list)
            .OrderBy(item => item.SortOrder)
            .ToListAsync(cancellationToken);
        var uses = await UsesAsync(list, cancellationToken);

        return [.. items.Select(item => new ListItemUsage(item, uses.GetValueOrDefault(item.Id)))];
    }

    private async Task<Dictionary<Guid, int>> UsesAsync(SchoolList list, CancellationToken cancellationToken)
    {
        if (list == SchoolList.DrivingSkills)
        {
            return await dbContext.Set<DrivingBooking>().AsNoTracking()
                .SelectMany(booking => booking.SkillGrades)
                .GroupBy(grade => grade.SkillId)
                .ToDictionaryAsync(group => group.Key, group => group.Count(), cancellationToken);
        }

        if (list == SchoolList.VehiclePapers)
        {
            return await dbContext.Set<VehiclePaper>().AsNoTracking()
                .GroupBy(paper => paper.KindId)
                .ToDictionaryAsync(group => group.Key, group => group.Count(), cancellationToken);
        }

        if (list == SchoolList.StaffPapers)
        {
            return await dbContext.Set<StaffPaper>().AsNoTracking()
                .GroupBy(paper => paper.KindId)
                .ToDictionaryAsync(group => group.Key, group => group.Count(), cancellationToken);
        }

        if (list == SchoolList.VehicleWorks)
        {
            // Grouping a union of the two tables is beyond the query translator, so each is counted on its own.
            var done = await dbContext.Set<VehicleEvent>().AsNoTracking()
                .Where(entry => entry.WorkId != null)
                .GroupBy(entry => entry.WorkId!.Value)
                .ToDictionaryAsync(group => group.Key, group => group.Count(), cancellationToken);
            var planned = await dbContext.Set<MaintenanceRule>().AsNoTracking()
                .GroupBy(rule => rule.WorkId)
                .ToDictionaryAsync(group => group.Key, group => group.Count(), cancellationToken);

            return done.Concat(planned).GroupBy(use => use.Key).ToDictionary(uses => uses.Key, uses => uses.Sum(use => use.Value));
        }

        var leads = dbContext.Set<Lead>().AsNoTracking();
        var counts = list switch
        {
            SchoolList.LeadSources => leads.GroupBy(lead => (Guid?)lead.SourceId),
            SchoolList.LostReasons => leads.Where(lead => lead.LostReasonId != null).GroupBy(lead => lead.LostReasonId),
            _ => throw new ArgumentOutOfRangeException(nameof(list), list, "The list is not known.")
        };

        return await counts.ToDictionaryAsync(group => group.Key!.Value, group => group.Count(), cancellationToken);
    }
}
