using AutoElite.Application.Contracts;

namespace AutoElite.Application.StudentPaths.Admission;

/// <summary>Takes back an admission to the internal exam given by hand by mistake.</summary>
/// <param name="ContractId">The contract.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record RevokeManualAdmissionCommand(Guid ContractId) : ICommand;

/// <summary>Takes back the admission and works the stage out again.</summary>
internal sealed class RevokeManualAdmissionCommandHandler(ContractAccess contractAccess, StudentPaths paths)
    : ICommandHandler<RevokeManualAdmissionCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RevokeManualAdmissionCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var contract = loadResult.Value;
        var revokeResult = contract.RevokeManualAdmission();
        if (revokeResult.IsFailure)
            return revokeResult;

        await paths.RefreshAsync(contract, cancellationToken);

        return Result.Success();
    }
}
