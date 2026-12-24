using AutoElite.Application.Settings;
using AutoElite.Application.Staff;
using AutoElite.Application.Users;

namespace AutoElite.Application.Leads;

/// <summary>
/// Gives new leads to managers in turn when the school distributes them <see cref="LeadDistribution.RoundRobin"/>: a lead
/// goes to the manager of its branch, or of any branch for a lead without one, whose last lead from the queue came the
/// longest ago, skipping those whose open leads have reached their limit. While everyone is at the limit, the lead
/// waits, and the scheduled job gives it to the first manager who frees a place.
/// </summary>
/// <remarks>
/// For the queue, a lead given but not yet taken into work holds a place too, so that the queue does not pile new
/// leads on one manager. The leads given in the same request are counted as well, since they are saved only at its end.
/// </remarks>
internal sealed class LeadQueue(
    SchoolSettingsProvider settingsProvider,
    IUserRoleRepository roleRepository,
    ILeadQueries leadQueries,
    IStaffAbsenceRepository absenceRepository,
    TimeProvider timeProvider)
{
    private readonly Dictionary<Guid, int> _givenNow = [];
    private readonly Dictionary<Guid, DateTime> _lastGivenNow = [];

    /// <summary>Finds the manager the queue would give a lead of the branch to now.</summary>
    /// <param name="branchId">The branch of the lead, if any.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The standing of the manager, or <see langword="null"/> if every manager is at the limit or there is none.</returns>
    public async Task<LeadQueueStanding?> PickAsync(Guid? branchId, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var away = await absenceRepository.GetAwayOnAsync(
            DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime), cancellationToken);
        var managers = (await roleRepository.GetActiveHoldersAsync(UserRole.Manager, branchId, cancellationToken))
            .Where(manager => !away.Contains(manager.Id))
            .ToList();
        if (managers.Count == 0)
            return null;

        var standings = (await leadQueries.GetQueueStandingsAsync([.. managers.Select(manager => manager.Id)], cancellationToken))
            .Select(standing => standing with
            {
                OpenLeads = standing.OpenLeads + _givenNow.GetValueOrDefault(standing.ManagerId),
                LastQueueLeadAtUtc = _lastGivenNow.TryGetValue(standing.ManagerId, out var given) ? given : standing.LastQueueLeadAtUtc
            });

        return standings
            .Where(standing => settings.LeadLimitFor(standing.ManagerId, standing.PersonalLimit) is not { } limit
                || standing.OpenLeads < limit)
            .OrderBy(standing => standing.LastQueueLeadAtUtc ?? DateTime.MinValue)
            .ThenBy(standing => standing.ManagerId)
            .FirstOrDefault();
    }

    /// <summary>
    /// Gives the lead to the next manager in turn, if the school distributes leads in turn and the lead is new and has
    /// no manager; otherwise leaves it as it is.
    /// </summary>
    /// <param name="lead">The lead.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Whether the lead got a manager.</returns>
    public async Task<bool> AssignAsync(Lead lead, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lead);

        if (lead is not { ManagerId: null, Status: LeadStatus.New }
            || (await settingsProvider.GetAsync(cancellationToken)).LeadDistribution != LeadDistribution.RoundRobin)
            return false;

        if (await PickAsync(lead.BranchId, cancellationToken) is not { } standing)
            return false;

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        if (lead.AssignManager(standing.ManagerId, null, utcNow).IsFailure)
            return false;

        _givenNow[standing.ManagerId] = _givenNow.GetValueOrDefault(standing.ManagerId) + 1;
        _lastGivenNow[standing.ManagerId] = utcNow;

        return true;
    }
}
