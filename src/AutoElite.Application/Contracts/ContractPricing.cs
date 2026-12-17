using AutoElite.Application.Pricing;
using AutoElite.Application.Settings;

namespace AutoElite.Application.Contracts;

/// <summary>
/// Prices a contract from the catalogs: applies a discount, adds services and sets the payment schedule, given
/// explicitly or planned from a template. Used when a contract is drawn up and when its money is changed later.
/// </summary>
internal sealed class ContractPricing(
    IDiscountRepository discountRepository,
    IAdditionalServiceRepository serviceRepository,
    IScheduleTemplateRepository templateRepository,
    SchoolSettingsProvider settingsProvider)
{
    /// <summary>Loads a discount and checks that it can be given to a contract in a currency today.</summary>
    /// <param name="discountId">The discount.</param>
    /// <param name="currency">The currency of the contract.</param>
    /// <param name="today">The current day of the school.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The copy of the discount for the contract, or a failure.</returns>
    public async Task<Result<ContractDiscount>> LoadDiscountAsync(
        Guid discountId, Currency currency, DateOnly today, CancellationToken cancellationToken)
    {
        var discount = await discountRepository.GetByIdAsync(discountId, cancellationToken);
        if (discount is null)
            return Result.Failure<ContractDiscount>(ApplicationErrors.NotFound<Discount>());

        var check = discount.CanBeAppliedTo(currency, today);

        return check.IsFailure ? Result.Failure<ContractDiscount>(check.Error) : ContractDiscount.Of(discount);
    }

    /// <summary>Loads an additional service of the catalog.</summary>
    /// <param name="serviceId">The service.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The service, or a not-found failure.</returns>
    public async Task<Result<AdditionalService>> LoadServiceAsync(Guid serviceId, CancellationToken cancellationToken)
    {
        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);

        return service is null ? Result.Failure<AdditionalService>(ApplicationErrors.NotFound<AdditionalService>()) : service;
    }

    /// <summary>
    /// Plans a payment schedule from a template, or from the school's default one when none is named; without a default,
    /// the whole price is due on the first day of training.
    /// </summary>
    /// <param name="templateId">The template, or <see langword="null"/> for the default.</param>
    /// <param name="price">The price to spread.</param>
    /// <param name="start">The first day of training.</param>
    /// <param name="end">The planned last day of training.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The planned parts, or a not-found failure for a template that does not exist.</returns>
    public async Task<Result<IReadOnlyList<PlannedInstallment>>> PlanAsync(
        Guid? templateId, Money price, DateOnly start, DateOnly end, CancellationToken cancellationToken)
    {
        var id = templateId ?? (await settingsProvider.GetAsync(cancellationToken)).DefaultScheduleTemplateId;
        if (id is not { } chosen)
            return Result.Success<IReadOnlyList<PlannedInstallment>>([new PlannedInstallment(start, price)]);

        var template = await templateRepository.GetByIdAsync(chosen, cancellationToken);
        if (template is null)
            return Result.Failure<IReadOnlyList<PlannedInstallment>>(ApplicationErrors.NotFound<PaymentScheduleTemplate>());

        return Result.Success(template.Plan(price, start, end));
    }

    /// <summary>Converts the parts given in a command into planned parts in a currency.</summary>
    /// <param name="parts">The parts as given.</param>
    /// <param name="currency">The currency of the contract.</param>
    /// <returns>The planned parts, or the failure of an amount.</returns>
    public static Result<IReadOnlyList<PlannedInstallment>> ToPlanned(IReadOnlyList<InstallmentInput> parts, Currency currency)
    {
        var planned = new List<PlannedInstallment>(parts.Count);
        foreach (var part in parts)
        {
            var amountResult = Money.Create(part.Amount, currency);
            if (amountResult.IsFailure)
                return Result.Failure<IReadOnlyList<PlannedInstallment>>(amountResult.Error);

            planned.Add(new PlannedInstallment(part.DueDate, amountResult.Value));
        }

        return planned;
    }

    /// <summary>Applies the money of an offer to a new contract: the discount, the services and the schedule.</summary>
    /// <param name="contract">The new contract.</param>
    /// <param name="offer">The offer.</param>
    /// <param name="today">The current day of the school.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Success, or the first failure encountered.</returns>
    public async Task<Result> ApplyOfferAsync(
        Contract contract, ContractOffer offer, DateOnly today, DateTime utcNow, CancellationToken cancellationToken)
    {
        if (offer.DiscountId is { } discountId)
        {
            var discountResult = await LoadDiscountAsync(discountId, contract.Price.Currency, today, cancellationToken);
            if (discountResult.IsFailure)
                return discountResult;

            var applyResult = contract.ApplyDiscount(discountResult.Value);
            if (applyResult.IsFailure)
                return applyResult;
        }

        foreach (var line in offer.Services ?? [])
        {
            var serviceResult = await LoadServiceAsync(line.ServiceId, cancellationToken);
            if (serviceResult.IsFailure)
                return serviceResult;

            var addResult = contract.AddService(serviceResult.Value, line.Quantity, utcNow);
            if (addResult.IsFailure)
                return addResult;
        }

        var scheduleResult = offer.Schedule is { Count: > 0 } parts
            ? ToPlanned(parts, contract.Price.Currency)
            : await PlanAsync(null, contract.Price, contract.StartDate, contract.EndDate, cancellationToken);
        if (scheduleResult.IsFailure)
            return scheduleResult;

        return contract.SetSchedule(scheduleResult.Value);
    }
}
