namespace AutoElite.Application.Pricing;

/// <summary>Stores the discounts of the school's catalog.</summary>
public interface IDiscountRepository : IRepository<Discount>
{
    /// <summary>Loads every discount, hidden ones included, for tracking.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The discounts, by name.</returns>
    Task<IReadOnlyList<Discount>> GetAllAsync(CancellationToken cancellationToken = default);
}

/// <summary>Stores the additional services of the school's catalog.</summary>
public interface IAdditionalServiceRepository : IRepository<AdditionalService>
{
    /// <summary>Loads every service, hidden ones included, for tracking.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The services, by name.</returns>
    Task<IReadOnlyList<AdditionalService>> GetAllAsync(CancellationToken cancellationToken = default);
}

/// <summary>Stores the payment schedule templates.</summary>
public interface IScheduleTemplateRepository : IRepository<PaymentScheduleTemplate>
{
    /// <summary>Loads every template, hidden ones included, for tracking.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The templates, in their order.</returns>
    Task<IReadOnlyList<PaymentScheduleTemplate>> GetAllAsync(CancellationToken cancellationToken = default);
}
