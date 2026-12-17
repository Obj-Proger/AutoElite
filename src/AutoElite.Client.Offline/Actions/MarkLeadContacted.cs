using AutoElite.Client.Api;

namespace AutoElite.Client.Offline.Actions;

/// <summary>The manager of a lead records that they contacted the person as planned; the planned contact is done.</summary>
/// <param name="LeadId">The lead.</param>
public sealed record MarkLeadContacted(Guid LeadId) : OfflineAction
{
    /// <inheritdoc />
    public override Task SendAsync(AutoEliteApiClient api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);

        return api.Api.V1.Leads[LeadId].Contacted.PostAsync(cancellationToken: cancellationToken);
    }
}
