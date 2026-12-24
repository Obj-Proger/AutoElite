namespace AutoElite.Mobile.Pages;

/// <summary>An instructor with a column of their own in the day of the office.</summary>
/// <param name="Id">The instructor.</param>
/// <param name="Name">The short name over the column.</param>
/// <param name="FullName">The full name, for a screen reader.</param>
/// <param name="Vehicle">The vehicle of a driving instructor, or <see langword="null"/>.</param>
public sealed record SchedulePerson(Guid Id, string Name, string FullName, string? Vehicle);
