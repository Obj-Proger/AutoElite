namespace AutoElite.Domain.ValueObjects;

/// <summary>What a paper of a vehicle says.</summary>
/// <param name="Number">The number, if given.</param>
/// <param name="ValidFrom">The first day, if given.</param>
/// <param name="ValidUntil">The last day, or <see langword="null"/> if the paper has no term.</param>
/// <param name="Note">A note, if given.</param>
public sealed record PaperContent(string? Number, DateOnly? ValidFrom, DateOnly? ValidUntil, string? Note);
