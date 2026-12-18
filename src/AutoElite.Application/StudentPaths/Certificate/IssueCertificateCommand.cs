using AutoElite.Application.Contracts;

namespace AutoElite.Application.StudentPaths.Certificate;

/// <summary>
/// Issues the certificate of completed training once both parts of the internal exam are passed. When the school
/// completes contracts on the certificate, the contract is completed on the day of issue too.
/// </summary>
/// <param name="ContractId">The contract.</param>
/// <param name="Number">The number of the certificate, unique in the school.</param>
/// <param name="IssuedOn">The day of issue.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record IssueCertificateCommand(Guid ContractId, string? Number, DateOnly IssuedOn) : ICommand;

/// <summary>Checks the internal exam and the number, issues the certificate and moves the stage on.</summary>
internal sealed class IssueCertificateCommandHandler(
    ContractAccess contractAccess, StudentPaths paths, IStudentPathReader reader, ICurrentUser currentUser)
    : ICommandHandler<IssueCertificateCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(IssueCertificateCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var contract = loadResult.Value;
        if (command.Number?.Trim() is { Length: > 0 } number && await reader.CertificateNumberTakenAsync(number, contract.Id, cancellationToken))
            return Result.Failure(ApplicationErrors.StudentPath.CertificateNumberTaken);

        var evaluation = await paths.EvaluateAsync(contract, cancellationToken);
        var issueResult = contract.IssueCertificate(
            command.Number,
            command.IssuedOn,
            evaluation.Path.InternalExam.PassedOn is not null,
            evaluation.Settings.ContractCompletion,
            currentUser.GetRequiredUserId(),
            evaluation.Today,
            evaluation.UtcNow);
        if (issueResult.IsFailure)
            return issueResult;

        await paths.RefreshAsync(contract, cancellationToken);

        return Result.Success();
    }
}
