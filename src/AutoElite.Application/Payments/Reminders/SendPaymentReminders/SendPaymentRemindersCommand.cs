namespace AutoElite.Application.Payments.Reminders.SendPaymentReminders;

/// <summary>
/// Reminds students of the parts of their payment schedules, as the school settings configure: some days before a
/// part is due and on the day itself, and tells the curator when a part becomes overdue.
/// </summary>
/// <remarks>
/// A scheduled job sends it every hour; reminders go out from the morning of the branch's day, and running it again
/// sends no reminder twice. Runs must not overlap.
/// </remarks>
[SystemRequest]
public sealed record SendPaymentRemindersCommand : ICommand;
