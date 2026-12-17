using AutoElite.Application.Settings;
using AutoElite.Application.Users;

namespace AutoElite.Application.Leads.GetLeadRouting;

/// <summary>
/// Works out the manager a new lead goes to as <see cref="CreateLead.CreateLeadCommand"/> would: a lead recorded by a
/// manager is theirs; otherwise the queue or the first to take it decides.
/// </summary>
internal sealed class GetLeadRoutingQueryHandler(
    SchoolSettingsProvider settingsProvider,
    IUserRoleRepository roleRepository,
    ILeadQueries leadQueries,
    LeadLimits leadLimits,
    LeadQueue leadQueue,
    ICurrentUser currentUser) : IQueryHandler<GetLeadRoutingQuery, LeadRouting>
{
    /// <inheritdoc />
    public async Task<Result<LeadRouting>> Handle(GetLeadRoutingQuery query, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var branchId = query.BranchId ?? DataScope.For(currentUser).HomeBranchId;

        if (currentUser.IsInRole(UserRole.Manager))
        {
            var callerId = currentUser.GetRequiredUserId();
            var standings = await leadQueries.GetQueueStandingsAsync([callerId], cancellationToken);
            var standing = standings.Count == 0 ? null : standings[0];

            return new LeadRouting(
                settings.LeadDistribution, true, callerId, standing?.ManagerName, standing?.InProgressLeads ?? 0,
                await leadLimits.ForAsync(callerId, cancellationToken), 0);
        }

        if (settings.LeadDistribution == LeadDistribution.RoundRobin)
        {
            var next = await leadQueue.PickAsync(branchId, cancellationToken);
            int? limit = next is null ? null : settings.LeadLimitFor(next.ManagerId, next.PersonalLimit);

            return new LeadRouting(
                settings.LeadDistribution, false, next?.ManagerId, next?.ManagerName, next?.OpenLeads, limit, 0);
        }

        var managers = await roleRepository.GetActiveHoldersAsync(UserRole.Manager, branchId, cancellationToken);

        return new LeadRouting(settings.LeadDistribution, false, null, null, null, null, managers.Count);
    }
}
