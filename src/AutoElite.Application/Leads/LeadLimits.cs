using AutoElite.Application.Settings;
using AutoElite.Application.Users;

namespace AutoElite.Application.Leads;

/// <summary>
/// Works out how many leads in progress a manager may work on at a time, by the limit mode of the school: none, one
/// shared limit, a shared limit with exceptions, or the limit on the card of each manager.
/// </summary>
internal sealed class LeadLimits(SchoolSettingsProvider settingsProvider, IUserRepository userRepository)
{
    /// <summary>Reads the limit of one manager.</summary>
    /// <param name="managerId">The identifier of the manager.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The limit, or <see langword="null"/> if the manager has none.</returns>
    public async Task<int?> ForAsync(Guid managerId, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var personal = settings.LeadLimitMode == LeadLimitMode.PerManager
            ? (await userRepository.GetByIdAsync(managerId, cancellationToken))?.LeadLimit ?? User.DefaultLeadLimit
            : User.DefaultLeadLimit;

        return settings.LeadLimitFor(managerId, personal);
    }
}
