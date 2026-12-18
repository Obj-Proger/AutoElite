namespace AutoElite.Domain.Events;

/// <summary>
/// Raised when a student reports an attempt at the exam in the traffic police; the curator is asked to confirm it.
/// </summary>
/// <param name="AttemptId">The identifier of the attempt.</param>
/// <param name="ContractId">The identifier of the contract.</param>
/// <param name="StudentId">The identifier of the student.</param>
/// <param name="OccurredOnUtc">The UTC time of the report.</param>
public sealed record StateExamReportedDomainEvent(Guid AttemptId, Guid ContractId, Guid StudentId, DateTime OccurredOnUtc) : IDomainEvent;
