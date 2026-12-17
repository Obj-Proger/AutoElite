using AutoElite.Application.Payments.Online;
using AutoElite.Infrastructure.Persistence.Configurations;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads and adds the single record of the online payment settings.</summary>
internal sealed class PaymentGatewaySettingsRepository(AutoEliteDbContext dbContext) : IPaymentGatewaySettingsRepository
{
    /// <inheritdoc />
    public Task<PaymentGatewaySettings?> GetAsync(CancellationToken cancellationToken = default) =>
        dbContext.Set<PaymentGatewaySettings>().FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(PaymentGatewaySettings settings)
    {
        var entry = dbContext.Set<PaymentGatewaySettings>().Add(settings);
        entry.Property(SchoolSettingsConfiguration.Singleton).CurrentValue = true;
    }
}
