using AutoElite.Application.Payments.Online;

namespace AutoElite.Application.Settings.PaymentGateway;

/// <summary>Reads the settings of online payment, for the administrator.</summary>
[RequireRoles(UserRole.Administrator)]
public sealed record GetPaymentGatewayQuery : IQuery<PaymentGatewayDetails>;

/// <summary>Reads the settings, creating the default ones on first use.</summary>
internal sealed class GetPaymentGatewayQueryHandler(PaymentGatewaySettingsProvider settingsProvider)
    : IQueryHandler<GetPaymentGatewayQuery, PaymentGatewayDetails>
{
    /// <inheritdoc />
    public async Task<Result<PaymentGatewayDetails>> Handle(GetPaymentGatewayQuery query, CancellationToken cancellationToken) =>
        PaymentGatewayDetails.From(await settingsProvider.GetAsync(cancellationToken));
}
