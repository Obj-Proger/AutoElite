using AutoElite.Application.Payments.Online;

namespace AutoElite.Application.Settings.PaymentGateway;

/// <summary>Lets students pay online, or stops it; payments and refunds already started still finish.</summary>
/// <param name="Enabled">Whether students can pay online.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record SetOnlinePaymentEnabledCommand(bool Enabled) : ICommand<PaymentGatewayDetails>;

/// <summary>Switches online payment on or off.</summary>
internal sealed class SetOnlinePaymentEnabledCommandHandler(PaymentGatewaySettingsProvider settingsProvider)
    : ICommandHandler<SetOnlinePaymentEnabledCommand, PaymentGatewayDetails>
{
    /// <inheritdoc />
    public async Task<Result<PaymentGatewayDetails>> Handle(SetOnlinePaymentEnabledCommand command, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var result = settings.SetEnabled(command.Enabled);

        return result.IsFailure ? Result.Failure<PaymentGatewayDetails>(result.Error) : PaymentGatewayDetails.From(settings);
    }
}
