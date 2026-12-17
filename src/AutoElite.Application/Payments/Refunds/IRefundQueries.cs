namespace AutoElite.Application.Payments.Refunds;

/// <summary>Reads what the refund estimate needs beyond the contract itself.</summary>
public interface IRefundQueries
{
    /// <summary>
    /// Counts the theory lessons planned for the student of a contract: the lessons, held or to come and not cancelled,
    /// of the groups the contract is enrolled in now.
    /// </summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<int> CountPlannedTheoryLessonsAsync(Guid contractId, CancellationToken cancellationToken = default);
}
