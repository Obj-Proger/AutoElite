using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Events;

/// <summary>Raised when a student moves to another stage of the way to the licence, forward or back.</summary>
/// <param name="ContractId">The identifier of the contract.</param>
/// <param name="StudentId">The identifier of the student.</param>
/// <param name="Previous">The stage before the change.</param>
/// <param name="Stage">The stage after the change.</param>
/// <param name="OccurredOnUtc">The UTC time of the change.</param>
public sealed record StudentStageChangedDomainEvent(
    Guid ContractId, Guid StudentId, StudentStage Previous, StudentStage Stage, DateTime OccurredOnUtc) : IDomainEvent;
