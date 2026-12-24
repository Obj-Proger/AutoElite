using System.Windows.Input;
using AutoElite.Mobile.Controls;

namespace AutoElite.Mobile.Pages;

/// <summary>A car in the list of the cars.</summary>
public sealed class VehicleEntry
{
    /// <summary>Gets the make and the model.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the licence plate.</summary>
    public required string Plate { get; init; }

    /// <summary>Gets whose the car is and its mileage.</summary>
    public required string Details { get; init; }

    /// <summary>Gets where the car is, such as in repair until a day.</summary>
    public required string Status { get; init; }

    /// <summary>Gets the tone of <see cref="Status"/>.</summary>
    public StatusTone StatusTone { get; init; }

    /// <summary>Gets the most urgent thing about the papers.</summary>
    public required string Papers { get; init; }

    /// <summary>Gets the tone of <see cref="Papers"/>.</summary>
    public StatusTone PapersTone { get; init; }

    /// <summary>Gets the service that is near or late, or <see langword="null"/>.</summary>
    public string? Service { get; init; }

    /// <summary>Gets the tone of <see cref="Service"/>.</summary>
    public StatusTone ServiceTone { get; init; }

    /// <summary>Gets a value indicating whether the car needs something.</summary>
    public bool NeedsAttention { get; init; }

    /// <summary>Gets the command that opens the car.</summary>
    public required ICommand OpenCommand { get; init; }
}

/// <summary>A service of a car by its plan.</summary>
/// <param name="Name">The kind of work.</param>
/// <param name="Share">How much of the way to it has passed, from 0 to 1.</param>
/// <param name="Left">What is left to it.</param>
/// <param name="Tone">The tone of <paramref name="Left"/>.</param>
public sealed record ServiceEntry(string Name, double Share, string Left, StatusTone Tone);

/// <summary>A paper of a car.</summary>
/// <param name="Name">The kind of the paper.</param>
/// <param name="Term">Until when it is valid.</param>
/// <param name="Tone">The tone of <paramref name="Term"/>.</param>
/// <param name="HasLine">Whether a line stands above, between it and the paper before.</param>
public sealed record PaperEntry(string Name, string Term, StatusTone Tone, bool HasLine);

/// <summary>An entry of the journal of a car.</summary>
/// <param name="Icon">The icon.</param>
/// <param name="Tone">The tone of the icon.</param>
/// <param name="Title">What happened.</param>
/// <param name="Details">The day, the mileage, the cost and who wrote it.</param>
/// <param name="HasLine">Whether a line stands above, between it and the entry before.</param>
public sealed record JournalEntry(string Icon, StatusTone Tone, string Title, string Details, bool HasLine);
