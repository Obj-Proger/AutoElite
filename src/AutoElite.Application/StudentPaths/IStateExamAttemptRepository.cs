namespace AutoElite.Application.StudentPaths;

/// <summary>Loads and adds the attempts at the exam in the traffic police.</summary>
public interface IStateExamAttemptRepository : IRepository<StateExamAttempt>
{
    /// <summary>Loads the attempts of a contract, confirmed or waiting, in the order of their days.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<StateExamAttempt>> GetOfContractAsync(Guid contractId, CancellationToken cancellationToken = default);

    /// <summary>Removes an attempt recorded by mistake.</summary>
    /// <param name="attempt">The attempt.</param>
    void Remove(StateExamAttempt attempt);
}
