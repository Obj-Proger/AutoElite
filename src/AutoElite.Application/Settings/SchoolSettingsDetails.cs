namespace AutoElite.Application.Settings;

/// <summary>
/// The school settings as the settings page shows them, section by section. Durations are in whole minutes. The profile
/// is public, as the website shows it.
/// </summary>
/// <param name="Name">The name of the school.</param>
/// <param name="Description">What the website tells about the school, if anything.</param>
/// <param name="Phone">The main phone number of the school, if given.</param>
/// <param name="Email">The main email address of the school, if given.</param>
/// <param name="DefaultCurrency">The ISO 4217 code of the currency offered by default.</param>
/// <param name="TimeZoneId">The IANA identifier of the school's time zone.</param>
/// <param name="QualityWindowSize">How many of the latest practice grades the quality score averages.</param>
/// <param name="LowRatingThreshold">The rating at or below which a lesson rating notifies the managers.</param>
/// <param name="StudentCancellationNoticeMinutes">How long before a lesson a student may still cancel it.</param>
/// <param name="LessonReminderLeadTimeMinutes">How long before a lesson the participants are reminded, longest first.</param>
/// <param name="AcceptedPaymentMethods">The ways the school takes money, which the form of a new payment offers.</param>
/// <param name="DefaultScheduleTemplateId">The payment schedule template a new contract starts with, if any.</param>
/// <param name="PaymentReminderDaysBefore">Days before a part of the schedule is due to remind the student; 0 is off.</param>
/// <param name="RemindOnDueDate">Whether to remind the student on the day a part is due as well.</param>
/// <param name="NotifyCuratorOfOverdue">Whether to tell the curator when a part becomes overdue.</param>
public sealed record SchoolSettingsDetails(
    string Name,
    string? Description,
    string? Phone,
    string? Email,
    string DefaultCurrency,
    string TimeZoneId,
    int QualityWindowSize,
    int LowRatingThreshold,
    int StudentCancellationNoticeMinutes,
    IReadOnlyList<int> LessonReminderLeadTimeMinutes,
    IReadOnlyList<PaymentMethod> AcceptedPaymentMethods,
    Guid? DefaultScheduleTemplateId,
    int PaymentReminderDaysBefore,
    bool RemindOnDueDate,
    bool NotifyCuratorOfOverdue)
{
    /// <summary>Copies the values of the settings record.</summary>
    /// <param name="settings">The settings record.</param>
    public static SchoolSettingsDetails From(SchoolSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return new SchoolSettingsDetails(
            settings.Name,
            settings.Description,
            settings.Phone?.Value,
            settings.Email?.Value,
            settings.DefaultCurrency.Code,
            settings.TimeZoneId,
            settings.QualityWindowSize,
            settings.LowRatingThreshold,
            (int)settings.StudentCancellationNotice.TotalMinutes,
            [.. settings.LessonReminderLeadTimes.Select(leadTime => (int)leadTime.TotalMinutes)],
            settings.AcceptedPaymentMethods,
            settings.DefaultScheduleTemplateId,
            settings.PaymentReminderDaysBefore,
            settings.RemindOnDueDate,
            settings.NotifyCuratorOfOverdue);
    }
}
