namespace AutoElite.Mobile.Pages;

/// <summary>A line of the hours and the pay of a month.</summary>
/// <param name="Name">What the line is for.</param>
/// <param name="Details">Where the amount comes from, or <see langword="null"/>.</param>
/// <param name="Value">The amount, or the hours when the school does not show the pay.</param>
/// <param name="HasLine">Whether a line stands above, between it and the one before.</param>
public sealed record PayLineEntry(string Name, string? Details, string Value, bool HasLine)
{
    /// <summary>Gets a value indicating whether there are details to show.</summary>
    public bool HasDetails => !string.IsNullOrWhiteSpace(Details);
}
