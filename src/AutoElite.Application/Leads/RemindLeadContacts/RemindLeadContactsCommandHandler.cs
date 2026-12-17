using AutoElite.Application.Common.Localization;
using AutoElite.Application.Notifications;
using AutoElite.Application.Settings;

namespace AutoElite.Application.Leads.RemindLeadContacts;

/// <summary>
/// Loads the contacts due for a reminder, notifies the people responsible and marks the contacts reminded. A contact
/// more than a day past its time is left without a reminder: the list of contacts to make shows it as overdue.
/// </summary>
internal sealed class RemindLeadContactsCommandHandler(
    SchoolSettingsProvider settingsProvider,
    ILeadRepository leadRepository,
    LocalTimes localTimes,
    Notifier notifier,
    TimeProvider timeProvider) : ICommandHandler<RemindLeadContactsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RemindLeadContactsCommand command, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var leads = await leadRepository.GetContactsToRemindAsync(
            utcNow - Lead.NextContactPastTolerance, utcNow + settings.NextContactReminderLeadTime, cancellationToken);

        foreach (var lead in leads)
        {
            lead.MarkNextContactReminded(utcNow);
            if ((lead.ManagerId ?? lead.NextContactSetByUserId) is not { } recipientId || lead.NextContactAtUtc is not { } contactAtUtc)
                continue;

            var localTime = await localTimes.ToLocalAsync(contactAtUtc, lead.BranchId, cancellationToken);
            await notifier.NotifyAsync(
                recipientId,
                NotificationType.LeadContactDue,
                EntityReference.Create(EntityKind.Lead, lead.Id).Value,
                lead.NextContactNote is null ? NotificationTexts.LeadContactDue : NotificationTexts.LeadContactDueWithNote,
                utcNow,
                cancellationToken,
                lead.ContactName,
                localTime,
                lead.NextContactNote);
        }

        return Result.Success();
    }
}
