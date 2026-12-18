using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;

namespace AutoElite.Client.Offline.Actions;

/// <summary>
/// A manager records a payment towards a contract, such as cash taken at a lesson without a network. The payment
/// carries the identifier the device chose, so that sending it again after an answer was lost records it once.
/// </summary>
/// <param name="PaymentId">The identifier of the payment, chosen on the device.</param>
/// <param name="ContractId">The contract.</param>
/// <param name="Amount">The amount in the currency of the contract, with at most two decimals.</param>
/// <param name="Method">How the money was paid.</param>
/// <param name="Purpose">What the payment is for.</param>
/// <param name="IsReceived">Whether the money is received, so that the payment counts towards the debt at once.</param>
/// <param name="ReceiptNumber">The number of the receipt the office gave, if any.</param>
public sealed record RegisterContractPayment(
    Guid PaymentId,
    Guid ContractId,
    decimal Amount,
    PaymentMethod Method,
    string Purpose,
    bool IsReceived,
    string? ReceiptNumber = null) : OfflineAction
{
    /// <inheritdoc />
    public override Task SendAsync(AutoEliteApiClient api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);

        // The OpenAPI document describes decimals as doubles; two decimals of money survive the conversion.
        return api.Api.V1.Contracts[ContractId].Payments.PostAsync(
            new RegisterPaymentCommand
            {
                ContractId = ContractId,
                PaymentId = PaymentId,
                Amount = (double)Amount,
                Method = Method,
                Purpose = Purpose,
                ConfirmNow = IsReceived,
                ReceiptNumber = ReceiptNumber
            },
            cancellationToken: cancellationToken);
    }
}
