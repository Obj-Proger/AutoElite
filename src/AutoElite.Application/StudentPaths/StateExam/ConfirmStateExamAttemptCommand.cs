namespace AutoElite.Application.StudentPaths.StateExam;

/// <summary>Confirms an attempt a student reported, so that it counts.</summary>
/// <param name="AttemptId">The attempt.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record ConfirmStateExamAttemptCommand(Guid AttemptId) : ICommand;

/// <summary>Confirms the attempt and works the stage out again.</summary>
internal sealed class ConfirmStateExamAttemptCommandHandler(
    StateExamAttempts attempts, StudentPaths paths, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<ConfirmStateExamAttemptCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ConfirmStateExamAttemptCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await attempts.LoadAsync(command.AttemptId, staffOnly: true, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var (attempt, contract, _) = loadResult.Value;
        var confirmResult = attempt.ConfirmReport(currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime);
        if (confirmResult.IsFailure)
            return confirmResult;

        await paths.RefreshAsync(contract, cancellationToken);

        return Result.Success();
    }
}
