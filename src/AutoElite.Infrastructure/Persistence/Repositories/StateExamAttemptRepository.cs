using AutoElite.Application.StudentPaths;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads, adds and removes the attempts at the exam in the traffic police.</summary>
internal sealed class StateExamAttemptRepository(AutoEliteDbContext dbContext)
    : Repository<StateExamAttempt>(dbContext), IStateExamAttemptRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<StateExamAttempt>> GetOfContractAsync(Guid contractId, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(attempt => attempt.ContractId == contractId)
            .OrderBy(attempt => attempt.TakenOn)
            .ThenBy(attempt => attempt.TakenAt)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Remove(StateExamAttempt attempt) => Aggregates.Remove(attempt);
}
