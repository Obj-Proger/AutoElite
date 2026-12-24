namespace AutoElite.Mobile.Pages;

/// <summary>A driving lesson whose booking is to be cancelled, passed to the page that cancels it.</summary>
/// <param name="SlotId">The slot of the lesson.</param>
/// <param name="Start">The start of the lesson.</param>
/// <param name="End">The end of the lesson.</param>
/// <param name="Instructor">The full name of the instructor.</param>
/// <param name="ContractId">The contract, whose hours a late cancellation may burn.</param>
/// <param name="Student">The student when the staff cancels, or <see langword="null"/> when the student does.</param>
public sealed record CancelLessonRequest(
    Guid SlotId, DateTimeOffset Start, DateTimeOffset End, string? Instructor, Guid? ContractId, string? Student);
