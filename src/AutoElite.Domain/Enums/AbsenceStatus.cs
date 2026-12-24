namespace AutoElite.Domain.Enums;

/// <summary>What has been decided about an absence.</summary>
public enum AbsenceStatus
{
    /// <summary>It waits for the decision of an administrator and changes nothing in the schedule yet.</summary>
    Requested = 1,

    /// <summary>It is in force.</summary>
    Approved = 2,

    /// <summary>An administrator declined it.</summary>
    Declined = 3,

    /// <summary>It was called off.</summary>
    Cancelled = 4
}
