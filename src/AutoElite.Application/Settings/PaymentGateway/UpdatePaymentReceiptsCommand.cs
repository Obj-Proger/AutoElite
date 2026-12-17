using AutoElite.Application.Payments.Online;

namespace AutoElite.Application.Settings.PaymentGateway;

/// <summary>
/// Sets whether the payment service sends receipts under Federal Law 54-FZ ("Receipts from YooKassa") and what they
/// say about the school's taxes.
/// </summary>
/// <param name="Enabled">Whether receipts are sent; only YooKassa sends them.</param>
/// <param name="TaxSystem">The school's tax system; required when receipts are sent.</param>
/// <param name="VatRate">The VAT rate of the school's services; required when receipts are sent.</param>
/// <param name="SendSettlementReceipts">Whether to send a receipt of full settlement when a contract is completed.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdatePaymentReceiptsCommand(
    bool Enabled, TaxSystem? TaxSystem, VatRate? VatRate, bool SendSettlementReceipts) : ICommand<PaymentGatewayDetails>;

/// <summary>Updates the receipt settings.</summary>
internal sealed class UpdatePaymentReceiptsCommandHandler(PaymentGatewaySettingsProvider settingsProvider)
    : ICommandHandler<UpdatePaymentReceiptsCommand, PaymentGatewayDetails>
{
    /// <inheritdoc />
    public async Task<Result<PaymentGatewayDetails>> Handle(UpdatePaymentReceiptsCommand command, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var result = settings.UpdateReceipts(command.Enabled, command.TaxSystem, command.VatRate, command.SendSettlementReceipts);

        return result.IsFailure ? Result.Failure<PaymentGatewayDetails>(result.Error) : PaymentGatewayDetails.From(settings);
    }
}
