namespace AutoElite.Mobile.Pages;

/// <summary>An online payment the student started, passed to the page that waits for how it went.</summary>
/// <param name="PaymentId">The payment.</param>
/// <param name="ContractId">The contract it pays for.</param>
/// <param name="Number">The number of the contract.</param>
/// <param name="Amount">The amount.</param>
/// <param name="Currency">The ISO 4217 code of the currency.</param>
public sealed record PaymentResultRequest(Guid PaymentId, Guid ContractId, string Number, double Amount, string? Currency);
