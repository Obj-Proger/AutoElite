namespace AutoElite.Application.Payments.Reminders.RemindContractPayment;

/// <summary>
/// Reminds the student of a contract to pay, when the manager asks: of the next unpaid part of the schedule, overdue
/// or not, or of the whole debt for a contract without a schedule.
/// </summary>
/// <param name="ContractId">The contract.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record RemindContractPaymentCommand(Guid ContractId) : ICommand;
