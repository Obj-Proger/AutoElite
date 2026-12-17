namespace AutoElite.Application.Leads.RemoveLeadContact;

/// <summary>Removes the planned next contact of a lead without a contact.</summary>
/// <param name="LeadId">The identifier of the lead.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record RemoveLeadContactCommand(Guid LeadId) : ICommand;
