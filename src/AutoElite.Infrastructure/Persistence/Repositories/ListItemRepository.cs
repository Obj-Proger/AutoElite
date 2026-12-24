using AutoElite.Application.Lists;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads, adds and removes the items of the school's lists.</summary>
internal sealed class ListItemRepository(AutoEliteDbContext dbContext) : Repository<ListItem>(dbContext), IListItemRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ListItem>> GetListAsync(SchoolList list, CancellationToken cancellationToken = default) =>
        await Aggregates.Where(item => item.List == list).OrderBy(item => item.SortOrder).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<int> CountUsesAsync(ListItem item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);

        return ListItemUses.Of(DbContext, item.List, item.Id).CountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Remove(ListItem item) => Aggregates.Remove(item);
}

/// <summary>The records that refer to the items of each list.</summary>
internal static class ListItemUses
{
    /// <summary>Gets the identifiers of the records that refer to an item; a list without records gives none.</summary>
    /// <param name="dbContext">The context.</param>
    /// <param name="list">The list of the item.</param>
    /// <param name="itemId">The item.</param>
    public static IQueryable<Guid> Of(AutoEliteDbContext dbContext, SchoolList list, Guid itemId) => list switch
    {
        SchoolList.LeadSources => dbContext.Set<Lead>().Where(lead => lead.SourceId == itemId).Select(lead => lead.Id),
        SchoolList.LostReasons => dbContext.Set<Lead>().Where(lead => lead.LostReasonId == itemId).Select(lead => lead.Id),
        SchoolList.DrivingSkills => dbContext.Set<DrivingBooking>()
            .Where(booking => booking.SkillGrades.Any(grade => grade.SkillId == itemId))
            .Select(booking => booking.Id),
        SchoolList.VehiclePapers => dbContext.Set<VehiclePaper>().Where(paper => paper.KindId == itemId).Select(paper => paper.Id),
        SchoolList.StaffPapers => dbContext.Set<StaffPaper>().Where(paper => paper.KindId == itemId).Select(paper => paper.Id),
        SchoolList.VehicleWorks => dbContext.Set<VehicleEvent>().Where(entry => entry.WorkId == itemId).Select(entry => entry.Id)
            .Concat(dbContext.Set<MaintenanceRule>().Where(rule => rule.WorkId == itemId).Select(rule => rule.Id)),
        _ => throw new ArgumentOutOfRangeException(nameof(list), list, "The list is not known.")
    };
}
