namespace AutoElite.Application.StudentPaths.StateExam;

/// <summary>
/// Records an attempt at the exam in the traffic police. Staff record attempts that count at once; a student, if the
/// school lets them, reports their own, which counts once the staff confirm it.
/// </summary>
/// <param name="ContractId">The contract.</param>
/// <param name="Part">The part of the exam.</param>
/// <param name="Outcome">The outcome, or that the attempt is booked.</param>
/// <param name="TakenOn">The day.</param>
/// <param name="TakenAt">The time, if known.</param>
/// <param name="Score">Penalty points of driving or mistakes of theory, if known.</param>
/// <param name="Office">The office of the traffic police, if given.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.Student)]
public sealed record RecordStateExamAttemptCommand(
    Guid ContractId, ExamKind Part, StateExamOutcome Outcome, DateOnly TakenOn, TimeOnly? TakenAt, int? Score, string? Office)
    : ICommand<Guid>
{
    /// <summary>Gets what the attempt was.</summary>
    internal StateExamDetails Details => new(Part, Outcome, TakenOn, TakenAt, Score, Office);
}

/// <summary>Records the attempt and works the stage out again.</summary>
internal sealed class RecordStateExamAttemptCommandHandler(
    StudentPathAccess access,
    StudentPaths paths,
    IStateExamAttemptRepository attemptRepository,
    ICurrentUser currentUser) : ICommandHandler<RecordStateExamAttemptCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(RecordStateExamAttemptCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await access.LoadAsync(command.ContractId, cancellationToken);
        if (loadResult.IsFailure)
            return Result.Failure<Guid>(loadResult.Error);

        var contract = loadResult.Value;
        var byStudent = access.IsStudentOf(contract);
        var evaluation = await paths.EvaluateAsync(contract, cancellationToken);
        if (byStudent && !evaluation.Settings.StudentsMayReportStateExam)
            return Result.Failure<Guid>(ApplicationErrors.StudentPath.ReportsOff);

        var attemptResult = StateExamAttempt.Record(
            contract, command.Details, currentUser.GetRequiredUserId(), byStudent, evaluation.Today, evaluation.UtcNow);
        if (attemptResult.IsFailure)
            return Result.Failure<Guid>(attemptResult.Error);

        attemptRepository.Add(attemptResult.Value);
        await paths.RefreshAsync(contract, cancellationToken);

        return attemptResult.Value.Id;
    }
}
