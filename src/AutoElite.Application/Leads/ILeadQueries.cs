using AutoElite.Application.Common.Pagination;

namespace AutoElite.Application.Leads;

/// <summary>Reads leads for queries.</summary>
public interface ILeadQueries
{
    /// <summary>Reads one page of the leads that match the filter and are inside the scope, newest first.</summary>
    /// <param name="filter">The conditions of the list.</param>
    /// <param name="scope">The branches the caller may see; leads without a branch are in every scope.</param>
    /// <param name="page">The page to read.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<PagedList<LeadListItem>> GetListAsync(
        LeadListFilter filter, DataScope scope, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>Reads the card of a lead.</summary>
    /// <param name="leadId">The identifier of the lead.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The card, or <see langword="null"/> if the lead does not exist.</returns>
    Task<LeadDetails?> GetDetailsAsync(Guid leadId, CancellationToken cancellationToken = default);

    /// <summary>Counts the leads in progress that a manager is responsible for, in every branch.</summary>
    /// <param name="managerId">The identifier of the manager.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The number of the leads.</returns>
    Task<int> CountInProgressAsync(Guid managerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads how loaded each of the managers is, for the queue: their open leads and when the queue last gave them one.
    /// </summary>
    /// <param name="managerIds">The managers.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A standing for each manager that exists.</returns>
    Task<IReadOnlyList<LeadQueueStanding>> GetQueueStandingsAsync(
        IReadOnlyCollection<Guid> managerIds, CancellationToken cancellationToken = default);

    /// <summary>Finds the leads and students inside the scope with the given phone or email.</summary>
    /// <param name="phone">The phone, if any.</param>
    /// <param name="email">The email, if any.</param>
    /// <param name="exceptLeadId">The lead itself, which is not its own match, if it exists.</param>
    /// <param name="scope">The branches the caller may see.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<LeadMatches> FindMatchesAsync(
        PhoneNumber? phone, Email? email, Guid? exceptLeadId, DataScope scope, CancellationToken cancellationToken = default);
}
