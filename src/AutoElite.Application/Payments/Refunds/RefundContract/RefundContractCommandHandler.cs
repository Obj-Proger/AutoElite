using AutoElite.Application.Contracts;

namespace AutoElite.Application.Payments.Refunds.RefundContract;

/// <summary>Returns the money over the contract's payments and terminates the contract if asked.</summary>
internal sealed class RefundContractCommandHandler(
    ContractAccess contractAccess,
    ContractRefunds contractRefunds,
    IPermissions permissions,
    TimeProvider timeProvider) : ICommandHandler<RefundContractCommand, RefundOutcome>
{
    private static readonly UserRole[] _staffRoles = [UserRole.Administrator, UserRole.Manager];

    /// <inheritdoc />
    public async Task<Result<RefundOutcome>> Handle(RefundContractCommand command, CancellationToken cancellationToken)
    {
        if (command.Terminate && !await permissions.AllowsAsync(Permission.TerminateContract, _staffRoles, cancellationToken))
            return Result.Failure<RefundOutcome>(ApplicationErrors.Auth.PermissionNotGranted);

        var contractResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (contractResult.IsFailure)
            return Result.Failure<RefundOutcome>(contractResult.Error);

        var contract = contractResult.Value;
        var amountResult = Money.Create(command.Amount, contract.Price.Currency);
        if (amountResult.IsFailure)
            return Result.Failure<RefundOutcome>(amountResult.Error);

        // A refund through the payment service cannot be taken back, so everything that could stop the termination is
        // checked before any money moves.
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        if (command.Terminate)
        {
            var checkResult = ClosingDate.Check(command.TerminatedOn!.Value, utcNow) is { IsFailure: true } dateResult
                ? dateResult
                : contract.CanTerminate(command.Reason, command.TerminatedOn.Value, utcNow);
            if (checkResult.IsFailure)
                return Result.Failure<RefundOutcome>(checkResult.Error);
        }

        var payments = await contractRefunds.RefundableAsync(contract.Id, cancellationToken);
        var refundResult = await contractRefunds.RefundAsync(
            contract, payments, amountResult.Value, command.Way, command.Reason, cancellationToken);
        if (refundResult.IsFailure || !command.Terminate)
            return refundResult;

        var terminateResult = contract.Terminate(command.Reason, command.TerminatedOn!.Value, utcNow);

        return terminateResult.IsFailure ? Result.Failure<RefundOutcome>(terminateResult.Error) : refundResult;
    }
}
