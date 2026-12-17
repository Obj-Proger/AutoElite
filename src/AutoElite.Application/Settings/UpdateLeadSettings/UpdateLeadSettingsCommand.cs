namespace AutoElite.Application.Settings.UpdateLeadSettings;

/// <summary>
/// Replaces the section «Leads» of the settings. The limits hold for the next lead a manager takes; leads already in
/// work stay with their managers. The ranges are checked by the domain.
/// </summary>
/// <param name="Distribution">How a new lead without a manager finds one.</param>
/// <param name="LimitMode">How the limit of leads in progress is set.</param>
/// <param name="SharedLimit">The limit shared by every manager, from 1 to 1000.</param>
/// <param name="Exceptions">The managers with a limit of their own, each once.</param>
/// <param name="NextContactReminderMinutes">How many minutes before a next contact its manager is reminded, from 0 to 1440.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateLeadSettingsCommand(
    LeadDistribution Distribution,
    LeadLimitMode LimitMode,
    int SharedLimit,
    IReadOnlyList<LeadLimitExceptionInput>? Exceptions,
    int NextContactReminderMinutes) : ICommand;

/// <summary>A manager with a limit of leads in progress of their own.</summary>
/// <param name="ManagerId">The identifier of the manager.</param>
/// <param name="Limit">The limit, from 1 to 1000.</param>
public sealed record LeadLimitExceptionInput(Guid ManagerId, int Limit);
