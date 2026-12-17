namespace AutoElite.Application.Settings.GetLeadSettings;

/// <summary>Reads the section «Leads» of the settings: the distribution, the limits and the next contact reminder.</summary>
[RequireRoles(UserRole.Administrator)]
public sealed record GetLeadSettingsQuery : IQuery<LeadSettingsDetails>;
