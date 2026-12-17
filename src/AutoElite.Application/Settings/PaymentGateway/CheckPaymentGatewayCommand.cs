using AutoElite.Application.Payments.Online;

namespace AutoElite.Application.Settings.PaymentGateway;

/// <summary>
/// Checks that the payment service accepts the school's account and key, and records it, so that online payment can
/// be switched on.
/// </summary>
[RequireRoles(UserRole.Administrator)]
public sealed record CheckPaymentGatewayCommand : ICommand<PaymentGatewayDetails>;

/// <summary>Calls the service with the stored account and records the check when it works.</summary>
internal sealed class CheckPaymentGatewayCommandHandler(
    PaymentGatewaySettingsProvider settingsProvider,
    OnlinePayments onlinePayments,
    IPaymentGateway gateway,
    TimeProvider timeProvider) : ICommandHandler<CheckPaymentGatewayCommand, PaymentGatewayDetails>
{
    /// <inheritdoc />
    public async Task<Result<PaymentGatewayDetails>> Handle(CheckPaymentGatewayCommand command, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        if (settings.Provider is not { } provider)
            return Result.Failure<PaymentGatewayDetails>(DomainErrors.PaymentGatewaySettings.NotConfigured);

        var accountResult = await onlinePayments.AccountOfAsync(provider, cancellationToken);
        if (accountResult.IsFailure)
            return Result.Failure<PaymentGatewayDetails>(DomainErrors.PaymentGatewaySettings.NotConfigured);

        var checkResult = await gateway.CheckAsync(accountResult.Value, cancellationToken);
        if (checkResult.IsFailure)
            return Result.Failure<PaymentGatewayDetails>(checkResult.Error);

        var markResult = settings.MarkChecked(timeProvider.GetUtcNow().UtcDateTime);

        return markResult.IsFailure ? Result.Failure<PaymentGatewayDetails>(markResult.Error) : PaymentGatewayDetails.From(settings);
    }
}
