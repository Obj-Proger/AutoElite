namespace AutoElite.Domain.Enums;

/// <summary>What happened to a lead, besides its status and notes, for the lead journal.</summary>
public enum LeadActivityKind
{
    /// <summary>A manager became responsible for the lead, given by a person or by the queue.</summary>
    ManagerAssigned = 1,

    /// <summary>The next contact was set or moved.</summary>
    NextContactSet = 2,

    /// <summary>The person was reached, which closes the next contact.</summary>
    Contacted = 3,

    /// <summary>The next contact was removed without a contact.</summary>
    NextContactRemoved = 4,

    /// <summary>The lead was returned to the new leads without a manager, such as when its manager left.</summary>
    ReturnedToPool = 5
}
