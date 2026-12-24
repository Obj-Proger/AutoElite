namespace AutoElite.Web.Common;

/// <summary>What the dialog of a paper gives to save.</summary>
/// <param name="KindId">The kind, an item of a list of the school.</param>
/// <param name="Number">The number, if any.</param>
/// <param name="ValidFrom">The first day, if any.</param>
/// <param name="ValidUntil">The last day, or <see langword="null"/> without a term.</param>
/// <param name="Note">A note, if any.</param>
public sealed record PaperDraft(Guid KindId, string? Number, DateOnly? ValidFrom, DateOnly? ValidUntil, string? Note);
