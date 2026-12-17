namespace AutoElite.Application.Payments.Refunds.RefundContract;

/// <summary>
/// Returns part or all of the money paid under a contract (FR-11.3), over its confirmed payments, the latest first,
/// and, if asked, terminates the contract in the same action. The amount is taken off the paid amount, so the debt
/// grows back.
/// </summary>
/// <param name="ContractId">The contract.</param>
/// <param name="Amount">The amount to return, in the contract currency; at most what can still be returned.</param>
/// <param name="Way">How the money goes back.</param>
/// <param name="Reason">Why the money is returned; also the reason of the termination. Required.</param>
/// <param name="Terminate">Whether to terminate the contract as well; this needs the permission to terminate.</param>
/// <param name="TerminatedOn">The day of termination, when terminating: not in the future.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
[RequirePermission(Permission.RefundPayments)]
public sealed record RefundContractCommand(
    Guid ContractId,
    decimal Amount,
    RefundWay Way,
    string? Reason,
    bool Terminate = false,
    DateOnly? TerminatedOn = null) : ICommand<RefundOutcome>;
