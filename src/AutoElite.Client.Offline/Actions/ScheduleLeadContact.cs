using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;

namespace AutoElite.Client.Offline.Actions;

/// <summary>The manager of a lead plans when to contact the person next, with what it is about.</summary>
/// <param name="LeadId">The lead.</param>
/// <param name="ContactAtUtc">When to contact the person.</param>
/// <param name="Note">What the contact is about, if anything.</param>
public sealed record ScheduleLeadContact(Guid LeadId, DateTimeOffset ContactAtUtc, string? Note = null) : OfflineAction
{
    /// <inheritdoc />
    public override Task SendAsync(AutoEliteApiClient api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);

        return api.Api.V1.Leads[LeadId].NextContact.PutAsync(
            new ScheduleLeadContactCommand { LeadId = LeadId, ContactAtUtc = ContactAtUtc, Note = Note },
            cancellationToken: cancellationToken);
    }
}
