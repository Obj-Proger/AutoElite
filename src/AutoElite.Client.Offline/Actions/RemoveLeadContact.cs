using AutoElite.Client.Api;

namespace AutoElite.Client.Offline.Actions;

/// <summary>The manager of a lead takes back the planned contact without contacting the person.</summary>
/// <param name="LeadId">The lead.</param>
public sealed record RemoveLeadContact(Guid LeadId) : OfflineAction
{
    /// <inheritdoc />
    public override Task SendAsync(AutoEliteApiClient api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);

        return api.Api.V1.Leads[LeadId].NextContact.DeleteAsync(cancellationToken: cancellationToken);
    }
}
