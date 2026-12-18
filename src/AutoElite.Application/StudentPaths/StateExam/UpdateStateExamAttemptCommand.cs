namespace AutoElite.Application.StudentPaths.StateExam;

/// <summary>
/// Changes an attempt at the exam in the traffic police; a change by the staff also confirms a student's report, and a
/// student may change only their report that waits.
/// </summary>
/// <param name="AttemptId">The attempt.</param>
/// <param name="Part">The part of the exam.</param>
/// <param name="Outcome">The outcome, or that the attempt is booked.</param>
/// <param name="TakenOn">The day.</param>
/// <param name="TakenAt">The time, if known.</param>
/// <param name="Score">Penalty points of driving or mistakes of theory, if known.</param>
/// <param name="Office">The office of the traffic police, if given.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.Student)]
public sealed record UpdateStateExamAttemptCommand(
    Guid AttemptId, ExamKind Part, StateExamOutcome Outcome, DateOnly TakenOn, TimeOnly? TakenAt, int? Score, string? Office)
    : ICommand;

/// <summary>Changes the attempt and works the stage out again.</summary>
internal sealed class UpdateStateExamAttemptCommandHandler(StateExamAttempts attempts, StudentPaths paths, ICurrentUser currentUser)
    : ICommandHandler<UpdateStateExamAttemptCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateStateExamAttemptCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await attempts.LoadAsync(command.AttemptId, staffOnly: false, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var (attempt, contract, byStudent) = loadResult.Value;
        var evaluation = await paths.EvaluateAsync(contract, cancellationToken);
        var details = new StateExamDetails(command.Part, command.Outcome, command.TakenOn, command.TakenAt, command.Score, command.Office);
        var updateResult = attempt.Update(details, currentUser.GetRequiredUserId(), byStudent, evaluation.Today, evaluation.UtcNow);
        if (updateResult.IsFailure)
            return updateResult;

        await paths.RefreshAsync(contract, cancellationToken);

        return Result.Success();
    }
}
