namespace AutoElite.Application.Payments.Online;

/// <summary>Stores the single record of the online payment settings.</summary>
public interface IPaymentGatewaySettingsRepository
{
    /// <summary>Loads the record for tracking, or <see langword="null"/> if it was never created.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<PaymentGatewaySettings?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds the record.</summary>
    /// <param name="settings">The new record.</param>
    void Add(PaymentGatewaySettings settings);
}

/// <summary>Gives the online payment settings of the school, creating them switched off when there are none yet.</summary>
internal sealed class PaymentGatewaySettingsProvider(IPaymentGatewaySettingsRepository repository)
{
    // The record this request has loaded or created, so that a record not yet saved is not created twice.
    private PaymentGatewaySettings? _settings;

    /// <summary>Gets the settings, creating them on first use.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The settings.</returns>
    public async Task<PaymentGatewaySettings> GetAsync(CancellationToken cancellationToken)
    {
        if (_settings is not null)
            return _settings;

        var settings = await repository.GetAsync(cancellationToken);
        if (settings is null)
        {
            settings = PaymentGatewaySettings.CreateDefault();
            repository.Add(settings);
        }

        return _settings = settings;
    }
}
