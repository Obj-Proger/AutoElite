namespace AutoElite.Application.StudentPaths.StateExam;

/// <summary>Removes an attempt recorded by mistake; a student may remove only their report that waits.</summary>
/// <param name="AttemptId">The attempt.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.Student)]
public sealed record DeleteStateExamAttemptCommand(Guid AttemptId) : ICommand;

/// <summary>Removes the attempt and works the stage out again.</summary>
internal sealed class DeleteStateExamAttemptCommandHandler(
    StateExamAttempts attempts, IStateExamAttemptRepository attemptRepository, StudentPaths paths)
    : ICommandHandler<DeleteStateExamAttemptCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeleteStateExamAttemptCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await attempts.LoadAsync(command.AttemptId, staffOnly: false, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var (attempt, contract, _) = loadResult.Value;
        attemptRepository.Remove(attempt);
        await paths.RefreshAsync(contract, cancellationToken);

        return Result.Success();
    }
}
