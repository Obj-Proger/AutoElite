namespace AutoElite.Domain.Enums;

/// <summary>How many leads in progress one manager may work on at a time.</summary>
public enum LeadLimitMode
{
    /// <summary>As many as they like.</summary>
    None = 1,

    /// <summary>One number for every manager.</summary>
    Shared = 2,

    /// <summary>One number for every manager, except those given a number of their own.</summary>
    SharedWithExceptions = 3,

    /// <summary>Each manager has a number of their own, set on their card.</summary>
    PerManager = 4
}
