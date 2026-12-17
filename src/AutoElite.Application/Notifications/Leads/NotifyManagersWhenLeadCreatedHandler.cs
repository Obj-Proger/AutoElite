using AutoElite.Application.Common.Events;
using AutoElite.Application.Common.Localization;
using AutoElite.Application.Lists;
using AutoElite.Application.Settings;
using AutoElite.Application.Users;

namespace AutoElite.Application.Notifications.Leads;

/// <summary>
/// Tells the managers who can see a new lead that it arrived, as long as nobody is responsible for it yet. A lead
/// recorded by a manager is assigned to a manager at once, and that manager hears about it through the assignment. When
/// the school gives leads out in turn, nobody is told here: the manager the queue gives the lead to hears about it.
/// </summary>
internal sealed class NotifyManagersWhenLeadCreatedHandler(
    IRepository<Lead> leadRepository,
    IUserRoleRepository roleRepository,
    IListItemRepository listItemRepository,
    SchoolSettingsProvider settingsProvider,
    Notifier notifier) : IDomainEventHandler<LeadCreatedDomainEvent>
{
    /// <inheritdoc />
    public async Task Handle(LeadCreatedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var lead = await leadRepository.GetByIdAsync(domainEvent.LeadId, cancellationToken);
        if (lead is not { ManagerId: null, IsOpen: true }
            || (await settingsProvider.GetAsync(cancellationToken)).LeadDistribution == LeadDistribution.RoundRobin)
            return;

        var source = await listItemRepository.GetByIdAsync(lead.SourceId, cancellationToken)
            ?? throw new InvalidOperationException($"The source {lead.SourceId} of the lead {lead.Id} is missing.");
        var managers = await roleRepository.GetActiveHoldersAsync(UserRole.Manager, lead.BranchId, cancellationToken);

        notifier.NotifyAll(
            managers,
            NotificationType.NewLead,
            EntityReference.Create(EntityKind.Lead, lead.Id).Value,
            NotificationTexts.NewLead,
            domainEvent.OccurredOnUtc,
            lead.ContactName,
            ListItemName.Of(source));
    }
}
