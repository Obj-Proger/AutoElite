using AutoElite.Application.Leads;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>Keeps leads in memory and answers the lead-specific loads with the same filters the database applies.</summary>
internal sealed class FakeLeadRepository : InMemoryRepository<Lead>, ILeadRepository
{
    public Task<IReadOnlyList<Lead>> GetContactsToRemindAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Lead>>(
        [
            .. Items.Where(lead => lead.NextContactAtUtc >= fromUtc && lead.NextContactAtUtc <= toUtc
                    && lead.NextContactRemindedAtUtc is null && IsOpen(lead))
                .OrderBy(lead => lead.NextContactAtUtc)
        ]);

    public Task<IReadOnlyList<Lead>> GetWaitingForManagerAsync(int limit, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Lead>>(
        [
            .. Items.Where(lead => lead.ManagerId is null && lead.Status == LeadStatus.New)
                .OrderBy(lead => lead.CreatedAtUtc)
                .ThenBy(lead => lead.Id)
                .Take(limit)
        ]);

    public Task<IReadOnlyList<Lead>> GetOpenOfManagerAsync(Guid managerId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Lead>>([.. Items.Where(lead => lead.ManagerId == managerId && IsOpen(lead))]);

    private static bool IsOpen(Lead lead) => lead.Status is LeadStatus.New or LeadStatus.InProgress;
}
