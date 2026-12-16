namespace AutoElite.Application.Settings.UpdatePracticeSettings;

/// <summary>
/// Replaces the section «Practice» of the settings: until when a student may cancel a driving lesson, when the
/// participants of a lesson are reminded, how the quality of the training is scored and which rating of a lesson
/// alerts the managers. Durations are in whole minutes; the ranges are checked by the domain.
/// </summary>
/// <param name="StudentCancellationNoticeMinutes">The student cancellation notice, from 0 to 72 hours.</param>
/// <param name="LessonReminderLeadTimeMinutes">
/// Up to 3 distinct reminder lead times, each from 15 minutes to 7 days; empty turns reminders off.
/// </param>
/// <param name="QualityWindowSize">How many of the latest practice grades the quality score averages, from 1 to 50.</param>
/// <param name="LowRatingThreshold">The rating, from 1 to 4, at or below which a lesson rating notifies the managers.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdatePracticeSettingsCommand(
    int StudentCancellationNoticeMinutes,
    IReadOnlyList<int>? LessonReminderLeadTimeMinutes,
    int QualityWindowSize,
    int LowRatingThreshold) : ICommand;
