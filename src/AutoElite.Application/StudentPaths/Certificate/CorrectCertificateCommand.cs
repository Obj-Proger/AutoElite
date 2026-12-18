using AutoElite.Application.Contracts;

namespace AutoElite.Application.StudentPaths.Certificate;

/// <summary>Corrects the number or the day of an issued certificate of completed training.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="Number">The number of the certificate, unique in the school.</param>
/// <param name="IssuedOn">The day of issue.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record CorrectCertificateCommand(Guid ContractId, string? Number, DateOnly IssuedOn) : ICommand;

/// <summary>Checks the number and corrects the certificate.</summary>
internal sealed class CorrectCertificateCommandHandler(
    ContractAccess contractAccess, IStudentPathReader reader, LocalTimes localTimes, TimeProvider timeProvider)
    : ICommandHandler<CorrectCertificateCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(CorrectCertificateCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var contract = loadResult.Value;
        if (command.Number?.Trim() is { Length: > 0 } number && await reader.CertificateNumberTakenAsync(number, contract.Id, cancellationToken))
            return Result.Failure(ApplicationErrors.StudentPath.CertificateNumberTaken);

        var today = await localTimes.TodayAsync(timeProvider.GetUtcNow().UtcDateTime, contract.BranchId, cancellationToken);

        return contract.CorrectCertificate(command.Number, command.IssuedOn, today);
    }
}
