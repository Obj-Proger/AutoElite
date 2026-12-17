namespace AutoElite.Application.Payments.GetContractPayments;

/// <summary>Reads the history and hides contracts the caller may not see as not found.</summary>
internal sealed class GetContractPaymentsQueryHandler(IPaymentQueries paymentQueries, ICurrentUser currentUser)
    : IQueryHandler<GetContractPaymentsQuery, IReadOnlyList<PaymentItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<PaymentItem>>> Handle(GetContractPaymentsQuery query, CancellationToken cancellationToken)
    {
        var history = await paymentQueries.GetOfContractAsync(query.ContractId, cancellationToken);
        if (history is null || !MayRead(history, currentUser))
            return Result.Failure<IReadOnlyList<PaymentItem>>(ApplicationErrors.NotFound<Contract>());

        return Result.Success(history.Payments);
    }

    /// <summary>Whether the user may see the payments: staff of the contract's scope, or its student.</summary>
    /// <param name="history">The payments of the contract.</param>
    /// <param name="currentUser">The user.</param>
    internal static bool MayRead(ContractPayments history, ICurrentUser currentUser)
    {
        if (currentUser.IsInAnyRole(UserRole.Administrator, UserRole.Manager) && DataScope.For(currentUser).Includes(history.BranchId))
            return true;

        return history.StudentId == currentUser.UserId;
    }
}

/// <summary>Reads the refunds of the contract if the caller may see its payments.</summary>
internal sealed class GetContractRefundsQueryHandler(IPaymentQueries paymentQueries, ICurrentUser currentUser)
    : IQueryHandler<GetContractRefundsQuery, IReadOnlyList<RefundItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<RefundItem>>> Handle(GetContractRefundsQuery query, CancellationToken cancellationToken)
    {
        var history = await paymentQueries.GetOfContractAsync(query.ContractId, cancellationToken);
        if (history is null || !GetContractPaymentsQueryHandler.MayRead(history, currentUser))
            return Result.Failure<IReadOnlyList<RefundItem>>(ApplicationErrors.NotFound<Contract>());

        return Result.Success(history.Refunds);
    }
}
