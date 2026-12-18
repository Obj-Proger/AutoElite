namespace AutoElite.Domain.Enums;

/// <summary>The outcome of an attempt at a part of the exam in the traffic police.</summary>
public enum StateExamOutcome
{
    /// <summary>The student is booked to take the part on the day.</summary>
    Planned = 1,

    /// <summary>The student passed the part.</summary>
    Passed = 2,

    /// <summary>The student failed the part.</summary>
    Failed = 3,

    /// <summary>The student did not come.</summary>
    NoShow = 4
}
