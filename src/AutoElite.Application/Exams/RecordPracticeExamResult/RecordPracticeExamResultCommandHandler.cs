using AutoElite.Application.Contracts;
using AutoElite.Application.StudentPaths;

namespace AutoElite.Application.Exams.RecordPracticeExamResult;

/// <summary>
/// Loads the exam and the contract, checks that the student is admitted when the school requires it, records the result
/// and charges a retake beyond the free ones.
/// </summary>
internal sealed class RecordPracticeExamResultCommandHandler(
    ExamAccess examAccess,
    IContractRepository contractRepository,
    ICurrentUser currentUser,
    StudentPaths.StudentPaths paths,
    ExamRetakes retakes,
    TimeProvider timeProvider) : ICommandHandler<RecordPracticeExamResultCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RecordPracticeExamResultCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await examAccess.LoadForResultsAsync(command.ExamId, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var contract = await contractRepository.GetByIdAsync(command.ContractId, cancellationToken);
        if (contract is null)
            return Result.Failure(ApplicationErrors.NotFound<Contract>());

        var (exam, group) = loadResult.Value;
        var isFirstResult = exam.Results.All(result => result.ContractId != contract.Id);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var recordResult = exam.RecordPracticeResult(
            group, contract, command.Passed, command.Score, command.Comment, currentUser.GetRequiredUserId(), utcNow);
        if (recordResult.IsFailure)
            return Result.Failure(recordResult.Error);

        // The exam's own checks come first; a refusal here is not saved, so the result recorded above is dropped.
        if (isFirstResult)
        {
            var admissionResult = await paths.CheckAdmissionAsync(contract, cancellationToken);
            if (admissionResult.IsFailure)
                return admissionResult;
        }

        await retakes.ChargeIfPaidAsync(contract, exam.Kind, exam.Id, utcNow, cancellationToken);

        return Result.Success();
    }
}
