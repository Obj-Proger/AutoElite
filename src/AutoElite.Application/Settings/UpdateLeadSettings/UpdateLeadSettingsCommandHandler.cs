using AutoElite.Application.Users;

namespace AutoElite.Application.Settings.UpdateLeadSettings;

/// <summary>
/// Applies the rules of leads to the settings record, creating it first if the school has none yet. A manager given a
/// limit of their own must be an active manager.
/// </summary>
internal sealed class UpdateLeadSettingsCommandHandler(SchoolSettingsProvider settingsProvider, StaffMembers staffMembers)
    : ICommandHandler<UpdateLeadSettingsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateLeadSettingsCommand command, CancellationToken cancellationToken)
    {
        var exceptions = command.Exceptions ?? [];
        foreach (var managerId in exceptions.Select(exception => exception.ManagerId).Distinct())
        {
            if (await staffMembers.CheckAsync(managerId, UserRole.Manager, null, cancellationToken) == StaffCheck.NotInRole)
                return Result.Failure(ApplicationErrors.Lead.NotAManager);
        }

        var settings = await settingsProvider.GetAsync(cancellationToken);

        return settings.UpdateLeads(
            command.Distribution,
            command.LimitMode,
            command.SharedLimit,
            [.. exceptions.Select(exception => new LeadLimitException(exception.ManagerId, exception.Limit))],
            TimeSpan.FromMinutes(command.NextContactReminderMinutes));
    }
}
