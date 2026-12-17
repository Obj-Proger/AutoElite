namespace AutoElite.Application.Leads.RemindLeadContacts;

/// <summary>
/// Reminds the managers of the next contacts with their leads whose time, less the reminder time of the settings, has
/// come. The manager of the lead is reminded, or the one who planned the contact if the lead has no manager.
/// </summary>
/// <remarks>A scheduled job sends it every minute; running it again reminds of no contact twice.</remarks>
[SystemRequest]
public sealed record RemindLeadContactsCommand : ICommand;
