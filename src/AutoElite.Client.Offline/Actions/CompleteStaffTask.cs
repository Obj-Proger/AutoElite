using AutoElite.Client.Api;

namespace AutoElite.Client.Offline.Actions;

/// <summary>A member of the staff marks a task done, or sends it to be checked when its author asked for that.</summary>
/// <param name="TaskId">The task.</param>
public sealed record CompleteStaffTask(Guid TaskId) : OfflineAction
{
    /// <inheritdoc />
    public override Task SendAsync(AutoEliteApiClient api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);

        return api.Api.V1.StaffTasks[TaskId].Complete.PostAsync(cancellationToken: cancellationToken);
    }
}
