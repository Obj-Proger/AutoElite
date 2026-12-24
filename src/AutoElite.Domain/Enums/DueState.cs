namespace AutoElite.Domain.Enums;

/// <summary>How close the end of a term is: of a document or of the time until the next service.</summary>
/// <remarks>The greater the value, the more urgent the term, so the most urgent one of several is their maximum.</remarks>
public enum DueState
{
    /// <summary>There is time, or no term at all.</summary>
    Fine = 1,

    /// <summary>The term ends soon.</summary>
    Soon = 2,

    /// <summary>The term has passed.</summary>
    Overdue = 3
}
