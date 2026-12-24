namespace AutoElite.Domain.Enums;

/// <summary>Why a window of an instructor's typical week is not opened.</summary>
public enum WindowSkipReason
{
    /// <summary>The instructor or the vehicle is busy at the time.</summary>
    Busy = 1,

    /// <summary>The school rests on the day.</summary>
    DayOff = 2,

    /// <summary>The same window was withdrawn before.</summary>
    Withdrawn = 3,

    /// <summary>The vehicle is in repair or its insurance ends before the day.</summary>
    VehicleUnavailable = 4,

    /// <summary>The instructor is away or their driving licence ends before the day.</summary>
    InstructorUnavailable = 5
}
