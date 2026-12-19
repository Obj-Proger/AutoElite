namespace AutoElite.Application.Contracts;

/// <summary>Loads and adds contracts for commands.</summary>
public interface IContractRepository : IRepository<Contract>
{
    /// <summary>Determines whether a contract already has the number, ignoring case.</summary>
    /// <param name="number">The trimmed number.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<bool> NumberExistsAsync(string number, CancellationToken cancellationToken = default);

    /// <summary>Loads the active contracts a manager curates, which go to another manager when the manager leaves.</summary>
    /// <param name="curatorId">The identifier of the manager.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<Contract>> GetActiveCuratedByAsync(Guid curatorId, CancellationToken cancellationToken = default);

    /// <summary>Loads the active contracts that have a part of the payment schedule due within the days.</summary>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<Contract>> GetActiveWithInstallmentsDueAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    /// <summary>Loads the contracts of a student that are not terminated.</summary>
    /// <param name="studentId">The identifier of the student.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<Contract>> GetOpenOfStudentAsync(Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>Gets contracts by their identifiers; the missing ones are left out.</summary>
    /// <param name="ids">The identifiers.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The contracts found.</returns>
    Task<IReadOnlyList<Contract>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
}
