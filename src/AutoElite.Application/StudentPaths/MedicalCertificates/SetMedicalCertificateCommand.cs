using AutoElite.Application.Contracts;
using AutoElite.Application.Documents;

namespace AutoElite.Application.StudentPaths.MedicalCertificates;

/// <summary>Records, replaces or, with no number, clears a student's medical certificate.</summary>
/// <param name="StudentId">The student.</param>
/// <param name="Number">The number; empty to clear the certificate.</param>
/// <param name="Categories">The licence categories, if given.</param>
/// <param name="IssuedOn">The day of issue.</param>
/// <param name="ValidUntil">The last valid day; usually a year after the day of issue.</param>
/// <param name="DocumentId">The scan among the student's documents, if attached.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record SetMedicalCertificateCommand(
    Guid StudentId, string? Number, string? Categories, DateOnly IssuedOn, DateOnly ValidUntil, Guid? DocumentId) : ICommand;

/// <summary>
/// Records the certificate of a student who has a contract in the caller's scope and works the stages of the
/// student's contracts out again, since the school may require a valid certificate for admission.
/// </summary>
internal sealed class SetMedicalCertificateCommandHandler(
    IRepository<User> userRepository,
    IContractRepository contractRepository,
    IDocumentRepository documentRepository,
    StudentPaths paths,
    ICurrentUser currentUser,
    LocalTimes localTimes,
    TimeProvider timeProvider) : ICommandHandler<SetMedicalCertificateCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SetMedicalCertificateCommand command, CancellationToken cancellationToken)
    {
        var student = await userRepository.GetByIdAsync(command.StudentId, cancellationToken);
        var contracts = student is null ? [] : await contractRepository.GetOpenOfStudentAsync(student.Id, cancellationToken);
        var scope = DataScope.For(currentUser);
        if (student is null || !contracts.Any(contract => scope.Includes(contract.BranchId)))
            return Result.Failure(ApplicationErrors.NotFound<User>());

        MedicalCertificate? certificate = null;
        if (!string.IsNullOrWhiteSpace(command.Number))
        {
            if (command.DocumentId is { } documentId && documentId != Guid.Empty
                && await documentRepository.GetByIdAsync(documentId, cancellationToken) is null)
            {
                return Result.Failure(ApplicationErrors.NotFound<Document>());
            }

            var today = await localTimes.TodayAsync(timeProvider.GetUtcNow().UtcDateTime, student.BranchId, cancellationToken);
            var certificateResult = MedicalCertificate.Create(
                command.Number, command.Categories, command.IssuedOn, command.ValidUntil, command.DocumentId, today);
            if (certificateResult.IsFailure)
                return certificateResult;

            certificate = certificateResult.Value;
        }

        var setResult = student.SetMedicalCertificate(certificate);
        if (setResult.IsFailure)
            return setResult;

        foreach (var contract in contracts)
            await paths.RefreshAsync(contract, cancellationToken);

        return Result.Success();
    }
}
