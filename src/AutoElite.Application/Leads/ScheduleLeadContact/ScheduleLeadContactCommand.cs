namespace AutoElite.Application.Leads.ScheduleLeadContact;

/// <summary>
/// Plans the next contact with the person of an open lead, replacing the one planned before. The manager of the lead,
/// or the one who planned it if there is no manager, is reminded as the settings say.
/// </summary>
/// <param name="LeadId">The identifier of the lead.</param>
/// <param name="ContactAtUtc">When to contact, in UTC, within a year from now.</param>
/// <param name="Note">What the contact is about, if anything.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record ScheduleLeadContactCommand(Guid LeadId, DateTime ContactAtUtc, string? Note) : ICommand;
