namespace AutoElite.Domain.Entities;

/// <summary>
/// A manager whose limit of leads in progress differs from the one shared by every manager, kept with
/// <see cref="SchoolSettings"/> for <see cref="Enums.LeadLimitMode.SharedWithExceptions"/>.
/// </summary>
public sealed class LeadLimitException
{
    /// <summary>Gets the identifier of the manager.</summary>
    public Guid ManagerId { get; private set; }

    /// <summary>Gets the leads in progress the manager may work on at a time.</summary>
    public int Limit { get; private set; }

    /// <summary>Creates an exception; the settings validate the values.</summary>
    /// <param name="managerId">The identifier of the manager.</param>
    /// <param name="limit">The limit of the manager.</param>
    public LeadLimitException(Guid managerId, int limit)
    {
        ManagerId = managerId;
        Limit = limit;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private LeadLimitException()
    {
    }
}
