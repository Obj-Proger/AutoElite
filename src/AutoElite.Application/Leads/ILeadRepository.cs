namespace AutoElite.Application.Leads;

/// <summary>Loads leads for the scheduled work on them: the reminders of next contacts and the queue.</summary>
public interface ILeadRepository : IRepository<Lead>
{
    /// <summary>
    /// Loads the open leads whose next contact has not been reminded and falls between the two times, earliest first.
    /// </summary>
    /// <param name="fromUtc">The earliest contact to remind; older ones are left, as their time has long passed.</param>
    /// <param name="toUtc">The latest contact to remind.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<Lead>> GetContactsToRemindAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    /// <summary>Loads the new leads without a manager, oldest first, for the queue to give out.</summary>
    /// <param name="limit">The most leads to load.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<Lead>> GetWaitingForManagerAsync(int limit, CancellationToken cancellationToken = default);

    /// <summary>Loads the open leads a manager is responsible for.</summary>
    /// <param name="managerId">The identifier of the manager.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<Lead>> GetOpenOfManagerAsync(Guid managerId, CancellationToken cancellationToken = default);
}
