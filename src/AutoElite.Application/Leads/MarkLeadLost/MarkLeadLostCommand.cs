namespace AutoElite.Application.Leads.MarkLeadLost;

/// <summary>Records that an open lead will not become a student, with the reason for the loss statistics (FR-2.3).</summary>
/// <param name="LeadId">The identifier of the lead.</param>
/// <param name="ReasonId">The item of the lost reasons that says why; it must not be hidden.</param>
/// <param name="Comment">More about why, if anything.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record MarkLeadLostCommand(Guid LeadId, Guid ReasonId, string? Comment) : ICommand;
