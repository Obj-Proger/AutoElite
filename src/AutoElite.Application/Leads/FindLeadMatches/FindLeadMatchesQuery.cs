namespace AutoElite.Application.Leads.FindLeadMatches;

/// <summary>
/// Finds the leads and students with the same phone or email as a lead being recorded or read, inside the caller's
/// scope: the person may have turned to the school before. It only warns; nothing is merged.
/// </summary>
/// <param name="Phone">The phone as typed; ignored unless it is a valid phone number.</param>
/// <param name="Email">The email as typed; ignored unless it is a valid address.</param>
/// <param name="ExceptLeadId">The lead itself, when it exists, so that it is not its own match.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record FindLeadMatchesQuery(string? Phone, string? Email, Guid? ExceptLeadId = null) : IQuery<LeadMatches>;
