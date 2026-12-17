namespace AutoElite.Application.Leads.MarkLeadContacted;

/// <summary>Records that the person of a lead was reached, which closes the planned next contact.</summary>
/// <param name="LeadId">The identifier of the lead.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record MarkLeadContactedCommand(Guid LeadId) : ICommand;
