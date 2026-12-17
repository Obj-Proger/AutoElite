using AutoElite.Application.Users;

namespace AutoElite.Application.Settings.GetLeadSettings;

/// <summary>Reads the rules of leads, or the defaults if the school has no settings yet, with the names of the managers.</summary>
internal sealed class GetLeadSettingsQueryHandler(SchoolSettingsProvider settingsProvider, IUserRepository userRepository)
    : IQueryHandler<GetLeadSettingsQuery, LeadSettingsDetails>
{
    /// <inheritdoc />
    public async Task<Result<LeadSettingsDetails>> Handle(GetLeadSettingsQuery query, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        Guid[] managerIds = [.. settings.LeadLimitExceptions.Select(exception => exception.ManagerId)];
        var managers = managerIds.Length == 0
            ? []
            : (await userRepository.GetByIdsAsync(managerIds, cancellationToken)).ToDictionary(user => user.Id);

        return new LeadSettingsDetails(
            settings.LeadDistribution,
            settings.LeadLimitMode,
            settings.SharedLeadLimit,
            [
                .. settings.LeadLimitExceptions.Select(exception => new LeadLimitExceptionItem(
                    exception.ManagerId,
                    managers.TryGetValue(exception.ManagerId, out var manager) ? manager.FullName.ToString() : null,
                    exception.Limit))
            ],
            (int)settings.NextContactReminderLeadTime.TotalMinutes);
    }
}
