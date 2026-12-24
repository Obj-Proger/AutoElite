namespace AutoElite.Mobile.Pages;

/// <summary>The lesson the completion page completes, passed to it when it is opened.</summary>
/// <param name="SlotId">The slot of the lesson.</param>
/// <param name="BookingId">The booking of the student, to leave its own note out of the earlier ones.</param>
/// <param name="ContractId">The contract the lesson is taken under, whose skills are graded.</param>
/// <param name="PlannedHours">The planned length of the lesson, offered as the hours it lasted.</param>
/// <param name="Student">The full name of the student.</param>
/// <param name="PhotoId">The profile photo of the student, if any.</param>
/// <param name="Time">The day and the time of the lesson.</param>
public sealed record CompletionRequest(
    Guid SlotId, Guid? BookingId, Guid? ContractId, decimal PlannedHours, string Student, Guid? PhotoId, string Time);
