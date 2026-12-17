namespace AutoElite.Application.Settings;

/// <summary>
/// The section «Leads» of the settings, which only administrators read: how new leads find a manager, how many leads a
/// manager may work on at a time and when the reminder of a next contact comes.
/// </summary>
/// <param name="Distribution">How a new lead without a manager finds one.</param>
/// <param name="LimitMode">How the limit of leads in progress is set.</param>
/// <param name="SharedLimit">The limit shared by every manager.</param>
/// <param name="Exceptions">The managers with a limit of their own, by name.</param>
/// <param name="NextContactReminderMinutes">How many minutes before a next contact its manager is reminded; 0 at the time.</param>
public sealed record LeadSettingsDetails(
    LeadDistribution Distribution,
    LeadLimitMode LimitMode,
    int SharedLimit,
    IReadOnlyList<LeadLimitExceptionItem> Exceptions,
    int NextContactReminderMinutes);

/// <summary>A manager with a limit of leads in progress of their own.</summary>
/// <param name="ManagerId">The identifier of the manager.</param>
/// <param name="ManagerName">The full name of the manager, or <see langword="null"/> if the user no longer exists.</param>
/// <param name="Limit">The limit of the manager.</param>
public sealed record LeadLimitExceptionItem(Guid ManagerId, string? ManagerName, int Limit);
