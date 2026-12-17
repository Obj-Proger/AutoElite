namespace AutoElite.Application.Leads.AssignWaitingLeads;

/// <summary>
/// Gives the new leads that wait for a manager to the managers in turn, oldest lead first, when the school distributes
/// leads in turn: a lead waits while every manager who can take it is at the limit, and goes to the first who frees a
/// place.
/// </summary>
/// <remarks>A scheduled job sends it every minute.</remarks>
[SystemRequest]
public sealed record AssignWaitingLeadsCommand : ICommand;
