namespace AutoElite.Domain.Enums;

/// <summary>How a new lead without a manager finds one.</summary>
public enum LeadDistribution
{
    /// <summary>Every manager who can see the lead is told about it, and the first to take it into work gets it.</summary>
    FirstToTake = 1,

    /// <summary>
    /// The school gives the lead to the managers of its branch in turn, skipping those at their limit; while everyone
    /// is at the limit, the lead waits for the first place to free up.
    /// </summary>
    RoundRobin = 2
}
