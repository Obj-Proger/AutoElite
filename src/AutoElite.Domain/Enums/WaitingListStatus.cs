namespace AutoElite.Domain.Enums;

/// <summary>The state of a student's place in the waiting list for driving windows.</summary>
public enum WaitingListStatus
{
    /// <summary>The student waits, possibly with a window held for them.</summary>
    Waiting = 1,

    /// <summary>The student booked a window offered from the list.</summary>
    Booked = 2,

    /// <summary>The student left the list.</summary>
    Left = 3,

    /// <summary>The last day the student was ready to wait for has passed.</summary>
    Expired = 4
}
