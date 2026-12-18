using AutoElite.Application.Contracts;

namespace AutoElite.Application.StudentPaths.Admission;

/// <summary>Admits a student to the internal exam by hand, whatever the school's conditions, and says why.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="Reason">Why the student is admitted.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record AdmitStudentManuallyCommand(Guid ContractId, string? Reason) : ICommand;

/// <summary>Admits the student and moves the stage on.</summary>
internal sealed class AdmitStudentManuallyCommandHandler(
    ContractAccess contractAccess, StudentPaths paths, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<AdmitStudentManuallyCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(AdmitStudentManuallyCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var contract = loadResult.Value;
        var admitResult = contract.AdmitManually(command.Reason, currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime);
        if (admitResult.IsFailure)
            return admitResult;

        await paths.RefreshAsync(contract, cancellationToken);

        return Result.Success();
    }
}
