using AutoElite.Application.Pricing;

namespace AutoElite.Application.Settings.UpdatePaymentScheduleSettings;

/// <summary>Changes the payment schedule a new contract starts with and the reminders about its parts.</summary>
/// <param name="DefaultScheduleTemplateId">The template a new contract starts with; empty for the whole price at once.</param>
/// <param name="PaymentReminderDaysBefore">Days before a part is due to remind the customer, from 0 (off) to 30.</param>
/// <param name="RemindOnDueDate">Whether to remind on the day a part is due as well.</param>
/// <param name="NotifyCuratorOfOverdue">Whether to tell the curator when a part becomes overdue.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdatePaymentScheduleSettingsCommand(
    Guid? DefaultScheduleTemplateId, int PaymentReminderDaysBefore, bool RemindOnDueDate, bool NotifyCuratorOfOverdue) : ICommand;

/// <summary>Checks that the template is offered and updates the settings.</summary>
internal sealed class UpdatePaymentScheduleSettingsCommandHandler(
    SchoolSettingsProvider settingsProvider, IScheduleTemplateRepository templateRepository)
    : ICommandHandler<UpdatePaymentScheduleSettingsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdatePaymentScheduleSettingsCommand command, CancellationToken cancellationToken)
    {
        if (command.DefaultScheduleTemplateId is { } templateId && templateId != Guid.Empty)
        {
            var template = await templateRepository.GetByIdAsync(templateId, cancellationToken);
            if (template is null)
                return Result.Failure(ApplicationErrors.NotFound<PaymentScheduleTemplate>());

            if (template.IsHidden)
                return Result.Failure(ApplicationErrors.Pricing.DefaultTemplateHidden);
        }

        var settings = await settingsProvider.GetAsync(cancellationToken);

        return settings.UpdatePaymentSchedule(
            command.DefaultScheduleTemplateId, command.PaymentReminderDaysBefore, command.RemindOnDueDate,
            command.NotifyCuratorOfOverdue);
    }
}
