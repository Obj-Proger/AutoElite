namespace AutoElite.Mobile.Pages;

/// <summary>A comment on a task.</summary>
/// <param name="Author">Who wrote it.</param>
/// <param name="Text">The comment.</param>
/// <param name="Details">Who wrote it, in short, and when.</param>
/// <param name="HasLine">Whether a line stands above, between it and the comment before.</param>
public sealed record TaskComment(string Author, string Text, string Details, bool HasLine);
