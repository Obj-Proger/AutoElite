using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Common.Pagination;
using AutoElite.Application.Leads;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>
/// Returns seeded cards and records the list arguments; the filtering itself is the infrastructure's job. The leads in
/// progress are counted from the leads given, if any, as are the standings of managers in the queue; matches are
/// seeded.
/// </summary>
/// <param name="leads">The leads to count.</param>
internal sealed class FakeLeadQueries(IEnumerable<Lead>? leads = null) : ILeadQueries
{
    private readonly Dictionary<Guid, LeadDetails> _details = [];

    public (LeadListFilter Filter, DataScope Scope, PageRequest Page)? LastListCall { get; private set; }

    public void Seed(LeadDetails details) => _details.Add(details.Id, details);

    public Task<PagedList<LeadListItem>> GetListAsync(
        LeadListFilter filter, DataScope scope, PageRequest page, CancellationToken cancellationToken = default)
    {
        LastListCall = (filter, scope, page);

        return Task.FromResult(PagedList<LeadListItem>.Empty(page));
    }

    public Task<LeadDetails?> GetDetailsAsync(Guid leadId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_details.GetValueOrDefault(leadId));

    /// <summary>Gets or sets the matches every search returns.</summary>
    public LeadMatches Matches { get; set; } = new([], []);

    /// <summary>Gets the arguments of the last search for matches.</summary>
    public (PhoneNumber? Phone, Email? Email, Guid? ExceptLeadId, DataScope Scope)? LastMatchCall { get; private set; }

    /// <summary>Gets the managers' personal limits and names, by manager, which the standings report.</summary>
    public Dictionary<Guid, (string Name, int Limit)> Managers { get; } = [];

    public Task<IReadOnlyList<LeadQueueStanding>> GetQueueStandingsAsync(
        IReadOnlyCollection<Guid> managerIds, CancellationToken cancellationToken = default)
    {
        var all = (leads ?? []).ToList();
        IReadOnlyList<LeadQueueStanding> standings =
        [
            .. managerIds.Select(id => new LeadQueueStanding(
                id,
                Managers.TryGetValue(id, out var manager) ? manager.Name : id.ToString(),
                Managers.TryGetValue(id, out var limited) ? limited.Limit : User.DefaultLeadLimit,
                all.Count(lead => lead.ManagerId == id && lead.Status is LeadStatus.New or LeadStatus.InProgress),
                all.Count(lead => lead.ManagerId == id && lead.Status == LeadStatus.InProgress),
                all.SelectMany(lead => lead.Activities)
                    .Where(activity => activity.ManagerId == id && activity.Kind == LeadActivityKind.ManagerAssigned
                        && activity.ByUserId is null)
                    .Select(activity => (DateTime?)activity.OccurredAtUtc)
                    .Max()))
        ];

        return Task.FromResult(standings);
    }

    public Task<LeadMatches> FindMatchesAsync(
        PhoneNumber? phone, Email? email, Guid? exceptLeadId, DataScope scope, CancellationToken cancellationToken = default)
    {
        LastMatchCall = (phone, email, exceptLeadId, scope);

        return Task.FromResult(Matches);
    }

    public Task<int> CountInProgressAsync(Guid managerId, CancellationToken cancellationToken = default) =>
        Task.FromResult((leads ?? []).Count(lead => lead.ManagerId == managerId && lead.Status == LeadStatus.InProgress));
}
