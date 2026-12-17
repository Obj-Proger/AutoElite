namespace AutoElite.Application.Leads.GetLeadRouting;

/// <summary>
/// Tells, before a lead is recorded, where it will go: to the manager recording it, to the next manager in turn, or to
/// every manager who can see it, the first of whom takes it.
/// </summary>
/// <param name="BranchId">The branch the lead will have, if any; for a manager, the manager's branch if not given.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record GetLeadRoutingQuery(Guid? BranchId) : IQuery<LeadRouting>;
