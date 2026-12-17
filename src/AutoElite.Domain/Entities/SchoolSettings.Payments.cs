namespace AutoElite.Domain.Entities;

/// <summary>The settings of payment schedules and of the reminders about their parts.</summary>
public sealed partial class SchoolSettings
{
    /// <summary>The default number of days before a part of the schedule is due that the student is reminded.</summary>
    public const int DefaultPaymentReminderDaysBefore = 3;

    /// <summary>The most days before a part of the schedule is due that a reminder can come.</summary>
    public const int MaxPaymentReminderDaysBefore = 30;

    /// <summary>
    /// Gets the payment schedule template a new contract starts with, or <see langword="null"/> to start with the
    /// whole price at once.
    /// </summary>
    public Guid? DefaultScheduleTemplateId { get; private set; }

    /// <summary>
    /// Gets how many days before a part of the schedule is due the student, or the customer, is reminded to pay;
    /// 0 turns this reminder off.
    /// </summary>
    public int PaymentReminderDaysBefore { get; private set; } = DefaultPaymentReminderDaysBefore;

    /// <summary>Gets a value indicating whether a reminder also comes on the day a part is due.</summary>
    public bool RemindOnDueDate { get; private set; } = true;

    /// <summary>Gets a value indicating whether the curator of a contract is told when a part becomes overdue.</summary>
    public bool NotifyCuratorOfOverdue { get; private set; } = true;

    /// <summary>Changes the payment schedule a new contract starts with and the reminders about its parts.</summary>
    /// <param name="defaultScheduleTemplateId">
    /// The template a new contract starts with, or <see langword="null"/> for the whole price at once. The caller
    /// checks that the template exists and is not hidden.
    /// </param>
    /// <param name="reminderDaysBefore">Days before a part is due to remind, from 0 (off) to <see cref="MaxPaymentReminderDaysBefore"/>.</param>
    /// <param name="remindOnDueDate">Whether to remind on the day a part is due as well.</param>
    /// <param name="notifyCuratorOfOverdue">Whether to tell the curator of a contract when a part becomes overdue.</param>
    /// <returns>A failure if the template identifier is an empty GUID or the number of days is out of range.</returns>
    public Result UpdatePaymentSchedule(
        Guid? defaultScheduleTemplateId, int reminderDaysBefore, bool remindOnDueDate, bool notifyCuratorOfOverdue)
    {
        if (defaultScheduleTemplateId == Guid.Empty)
            return Result.Failure(DomainErrors.SchoolSettings.ScheduleTemplateIdEmpty);

        if (reminderDaysBefore is < 0 or > MaxPaymentReminderDaysBefore)
            return Result.Failure(DomainErrors.SchoolSettings.PaymentReminderOutOfRange);

        DefaultScheduleTemplateId = defaultScheduleTemplateId;
        PaymentReminderDaysBefore = reminderDaysBefore;
        RemindOnDueDate = remindOnDueDate;
        NotifyCuratorOfOverdue = notifyCuratorOfOverdue;

        return Result.Success();
    }
}
