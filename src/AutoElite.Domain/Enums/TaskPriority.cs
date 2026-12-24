namespace AutoElite.Domain.Enums;

/// <summary>How much a staff task matters.</summary>
public enum TaskPriority
{
    /// <summary>An ordinary task.</summary>
    Normal = 1,

    /// <summary>A task that matters more than the ordinary ones.</summary>
    High = 2,

    /// <summary>A task to do before the others.</summary>
    Urgent = 3
}
