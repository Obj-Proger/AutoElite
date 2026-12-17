using AutoElite.Application.Leads;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads leads with their notes and status history, which the rules of the lead need.</summary>
internal sealed class LeadRepository(AutoEliteDbContext dbContext) : Repository<Lead>(dbContext), ILeadRepository
{
    /// <inheritdoc />
    /// <remarks>The two collections are read by separate queries, so that their rows do not multiply.</remarks>
    public override Task<Lead?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Aggregates
            .Include(lead => lead.Notes)
            .Include(lead => lead.StatusHistory)
            .AsSplitQuery()
            .FirstOrDefaultAsync(lead => lead.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Lead>> GetContactsToRemindAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(lead => lead.NextContactAtUtc >= fromUtc && lead.NextContactAtUtc <= toUtc
                && lead.NextContactRemindedAtUtc == null
                && (lead.Status == LeadStatus.New || lead.Status == LeadStatus.InProgress))
            .OrderBy(lead => lead.NextContactAtUtc)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Lead>> GetWaitingForManagerAsync(int limit, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(lead => lead.ManagerId == null && lead.Status == LeadStatus.New)
            .OrderBy(lead => lead.CreatedAtUtc)
            .ThenBy(lead => lead.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Lead>> GetOpenOfManagerAsync(Guid managerId, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Include(lead => lead.StatusHistory)
            .Where(lead => lead.ManagerId == managerId
                && (lead.Status == LeadStatus.New || lead.Status == LeadStatus.InProgress))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
}
