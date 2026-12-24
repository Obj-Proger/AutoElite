using AutoElite.Client.Api.Models;

namespace AutoElite.Web.Schedule;

/// <summary>Where a driving lesson starts, as a form holds it: a place of the catalogue, one typed by hand, or none.</summary>
public sealed class PlaceDraft
{
    /// <summary>Gets or sets the place of the catalogue.</summary>
    public Guid? PlaceId { get; set; }

    /// <summary>Gets or sets a value indicating whether the place is typed by hand.</summary>
    public bool IsTyped { get; set; }

    /// <summary>Gets or sets the place typed by hand.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Gets the place of the catalogue to send, or nothing when the place is typed.</summary>
    public Guid? SentId => IsTyped ? null : PlaceId;

    /// <summary>Gets the typed place to send, or nothing when it is of the catalogue.</summary>
    public string? SentText => IsTyped && !string.IsNullOrWhiteSpace(Text) ? Text.Trim() : null;

    /// <summary>Fills the draft with where a slot starts.</summary>
    /// <param name="slot">The slot, or <see langword="null"/> to clear the draft.</param>
    public void Fill(DrivingSlotItem? slot) => Fill(slot?.PlaceId, slot?.PlaceName);

    /// <summary>Fills the draft with a place.</summary>
    /// <param name="placeId">The place of the catalogue, if it is one.</param>
    /// <param name="text">The place typed by hand; not used for one of the catalogue.</param>
    public void Fill(Guid? placeId, string? text)
    {
        PlaceId = placeId;
        IsTyped = placeId is null && !string.IsNullOrWhiteSpace(text);
        Text = IsTyped ? text! : string.Empty;
    }
}
