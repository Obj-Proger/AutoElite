namespace AutoElite.Application.StudentPaths.StateExam;

/// <summary>
/// Loads an attempt at the exam in the traffic police with its contract for a change: staff of the contract's scope may
/// change any attempt, the student only their own report while it waits for confirmation.
/// </summary>
internal sealed class StateExamAttempts(IStateExamAttemptRepository attemptRepository, StudentPathAccess access)
{
    /// <summary>Loads the attempt and its contract if the caller may change it.</summary>
    /// <param name="attemptId">The attempt.</param>
    /// <param name="staffOnly">Whether only staff may make the change.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<StateExamChange>> LoadAsync(Guid attemptId, bool staffOnly, CancellationToken cancellationToken)
    {
        var attempt = await attemptRepository.GetByIdAsync(attemptId, cancellationToken);
        if (attempt is null)
            return Result.Failure<StateExamChange>(ApplicationErrors.NotFound<StateExamAttempt>());

        var contractResult = await access.LoadAsync(attempt.ContractId, cancellationToken);
        if (contractResult.IsFailure)
            return Result.Failure<StateExamChange>(ApplicationErrors.NotFound<StateExamAttempt>());

        var byStudent = access.IsStudentOf(contractResult.Value);
        if (byStudent && (staffOnly || !attempt.ReportedByStudent))
            return Result.Failure<StateExamChange>(ApplicationErrors.NotFound<StateExamAttempt>());

        if (byStudent && attempt.IsConfirmed)
            return Result.Failure<StateExamChange>(ApplicationErrors.StudentPath.ReportConfirmed);

        return new StateExamChange(attempt, contractResult.Value, byStudent);
    }
}

/// <summary>An attempt loaded for a change.</summary>
/// <param name="Attempt">The attempt.</param>
/// <param name="Contract">Its contract.</param>
/// <param name="ByStudent">Whether the student makes the change.</param>
internal sealed record StateExamChange(StateExamAttempt Attempt, Contract Contract, bool ByStudent);
