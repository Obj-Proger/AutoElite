using System.Windows.Input;

namespace AutoElite.Mobile.Pages;

/// <summary>A day of free practice slots on the booking page, ready to show.</summary>
public sealed class SlotDay
{
    /// <summary>Gets the day, such as «Понедельник, 7 декабря», in the time zone of the device.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the slots of the day by vehicle, instructor and place, the earliest first.</summary>
    public required IReadOnlyList<SlotGroup> Groups { get; init; }
}

/// <summary>The free slots of a day with the same vehicle, instructor and place.</summary>
public sealed class SlotGroup
{
    /// <summary>Gets the vehicle of the slots.</summary>
    public required string Vehicle { get; init; }

    /// <summary>Gets the instructor and the place where the lessons start.</summary>
    public required string Details { get; init; }

    /// <summary>Gets the slots, the earliest first.</summary>
    public required IReadOnlyList<SlotTime> Times { get; init; }
}

/// <summary>A free slot: its time, which books it when pressed.</summary>
public sealed class SlotTime
{
    /// <summary>Gets the time of the slot, such as «13:00 – 14:30», in the time zone of the device.</summary>
    public required string Time { get; init; }

    /// <summary>Gets the command that books the slot.</summary>
    public required ICommand BookCommand { get; init; }
}
