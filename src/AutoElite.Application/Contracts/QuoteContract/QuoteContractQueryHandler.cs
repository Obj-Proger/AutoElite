namespace AutoElite.Application.Contracts.QuoteContract;

/// <summary>Prices the contract the same way the contract itself will, without creating it.</summary>
internal sealed class QuoteContractQueryHandler(
    IRepository<Course> courseRepository,
    ContractPricing contractPricing,
    LocalTimes localTimes,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IQueryHandler<QuoteContractQuery, ContractQuote>
{
    /// <inheritdoc />
    public async Task<Result<ContractQuote>> Handle(QuoteContractQuery query, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetByIdAsync(query.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure<ContractQuote>(ApplicationErrors.NotFound<Course>());

        var currency = course.Price.Currency;
        var coursePriceResult = query.PriceAmount is { } amount ? Money.Create(amount, currency) : Result.Success(course.Price);
        if (coursePriceResult.IsFailure)
            return Result.Failure<ContractQuote>(coursePriceResult.Error);

        if (!coursePriceResult.Value.IsPositive)
            return Result.Failure<ContractQuote>(DomainErrors.Contract.PriceNotPositive);

        var services = new List<ContractQuoteService>();
        var servicesTotal = Money.Zero(currency);
        foreach (var line in query.Services ?? [])
        {
            var serviceResult = await contractPricing.LoadServiceAsync(line.ServiceId, cancellationToken);
            if (serviceResult.IsFailure)
                return Result.Failure<ContractQuote>(serviceResult.Error);

            var service = serviceResult.Value;
            if (!service.Price.HasSameCurrencyAs(course.Price))
                return Result.Failure<ContractQuote>(DomainErrors.Contract.CurrencyMismatch);

            if (line.Quantity is < 1 or > ContractServiceLine.MaxQuantity)
                return Result.Failure<ContractQuote>(DomainErrors.Contract.ServiceQuantityOutOfRange);

            var total = Money.Create(service.Price.Amount * line.Quantity, currency).Value;
            servicesTotal += total;
            services.Add(new ContractQuoteService(service.Id, service.Name, service.Unit, service.Price.Amount, line.Quantity, total.Amount));
        }

        ContractDiscount? discount = null;
        if (query.DiscountId is { } discountId)
        {
            var today = await localTimes.TodayAsync(
                timeProvider.GetUtcNow().UtcDateTime, DataScope.For(currentUser).HomeBranchId, cancellationToken);
            var discountResult = await contractPricing.LoadDiscountAsync(discountId, currency, today, cancellationToken);
            if (discountResult.IsFailure)
                return Result.Failure<ContractQuote>(discountResult.Error);

            discount = discountResult.Value;
        }

        var composition = Contract.ComposePrice(coursePriceResult.Value, discount, servicesTotal);
        if (composition.IsFailure)
            return Result.Failure<ContractQuote>(composition.Error);

        var price = composition.Value.Price;
        var schedule = query.EndDate > query.StartDate
            ? await contractPricing.PlanAsync(query.ScheduleTemplateId, price, query.StartDate, query.EndDate, cancellationToken)
            : Result.Success<IReadOnlyList<PlannedInstallment>>([new PlannedInstallment(query.StartDate, price)]);
        if (schedule.IsFailure)
            return Result.Failure<ContractQuote>(schedule.Error);

        return new ContractQuote(
            currency.Code,
            coursePriceResult.Value.Amount,
            services,
            servicesTotal.Amount,
            discount?.Name,
            composition.Value.DiscountAmount.Amount,
            price.Amount,
            [.. schedule.Value.Select(part => new InstallmentInput(part.DueDate, part.Amount.Amount))]);
    }
}
