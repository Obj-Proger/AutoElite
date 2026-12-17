namespace AutoElite.Domain.Events;

/// <summary>
/// Raised when a manager becomes the curator of a student's contract: the office chat of the student passes to them,
/// and they are notified unless they made the change themselves.
/// </summary>
/// <param name="ContractId">The identifier of the contract.</param>
/// <param name="StudentId">The identifier of the student.</param>
/// <param name="CuratorId">The identifier of the new curator.</param>
/// <param name="PreviousCuratorId">The identifier of the curator before, or <see langword="null"/> if there was none.</param>
/// <param name="AssignedByUserId">The user who made the change, or <see langword="null"/> for the system.</param>
/// <param name="OccurredOnUtc">The UTC time of the change.</param>
public sealed record ContractCuratorAssignedDomainEvent(
    Guid ContractId, Guid StudentId, Guid CuratorId, Guid? PreviousCuratorId, Guid? AssignedByUserId, DateTime OccurredOnUtc)
    : IDomainEvent;
