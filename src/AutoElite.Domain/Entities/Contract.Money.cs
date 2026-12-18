using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

// The money of the contract: what makes up the price, and the schedule it is paid by.
public sealed partial class Contract
{
    /// <summary>The decimals of <see cref="TheoryShare"/>.</summary>
    public const int TheoryShareDecimals = 8;

    private readonly List<ContractServiceLine> _services = [];
    private readonly List<ContractInstallment> _installments = [];

    /// <summary>Gets the agreed price of the course, before the discount.</summary>
    public Money CoursePrice { get; private set; } = null!;

    /// <summary>Gets the discount the contract got, copied from the catalog, or <see langword="null"/> if none.</summary>
    public ContractDiscount? Discount { get; private set; }

    /// <summary>Gets how much the discount takes off; zero without a discount.</summary>
    public Money DiscountAmount { get; private set; } = null!;

    /// <summary>Gets the additional services on the contract, in the order they were added.</summary>
    /// <remarks>Sorted on every read, since storage may load the lines in any order.</remarks>
    public IReadOnlyList<ContractServiceLine> Services =>
        [.. _services.OrderBy(service => service.AddedAtUtc).ThenBy(service => service.Id)];

    /// <summary>Gets the total of the additional services.</summary>
    public Money ServicesTotal => SumOf(_services, Price.Currency);

    /// <summary>
    /// Gets the share of the course price that pays for theory, from 0 to 1, copied from the course when the contract
    /// was drawn up; the rest pays for driving. A refund estimate uses it.
    /// </summary>
    public decimal TheoryShare { get; private set; }

    /// <summary>
    /// Gets the parts of the payment schedule, in the order they are due; empty when the contract has no schedule.
    /// Their amounts add up to the price.
    /// </summary>
    /// <remarks>Sorted on every read, since storage may load the parts in any order.</remarks>
    public IReadOnlyList<ContractInstallment> Installments => [.. _installments.OrderBy(installment => installment.Number)];

    /// <summary>Applies a discount of the catalog, replacing the one the contract had, or takes the discount off.</summary>
    /// <param name="discount">The discount, or <see langword="null"/> to take it off.</param>
    /// <returns>A failure if the contract is not active, the discount is in another currency, or it leaves nothing to pay.</returns>
    public Result ApplyDiscount(ContractDiscount? discount)
    {
        if (Status != ContractStatus.Active)
            return Result.Failure(DomainErrors.Contract.NotActive);

        return Reprice(CoursePrice, discount, _services);
    }

    /// <summary>Adds an additional service of the catalog; the price of the contract grows by it.</summary>
    /// <param name="service">The service; its name, unit and price are copied.</param>
    /// <param name="quantity">How many units, from 1 to <see cref="ContractServiceLine.MaxQuantity"/>.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The new line, or a failure if the contract is not active, the service is hidden or in another currency,
    /// or the quantity is out of range.</returns>
    public Result<ContractServiceLine> AddService(AdditionalService service, int quantity, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(service);

        if (Status != ContractStatus.Active)
            return Result.Failure<ContractServiceLine>(DomainErrors.Contract.NotActive);

        if (service.IsHidden)
            return Result.Failure<ContractServiceLine>(DomainErrors.AdditionalService.Hidden);

        if (!service.Price.HasSameCurrencyAs(Price))
            return Result.Failure<ContractServiceLine>(DomainErrors.Contract.CurrencyMismatch);

        var lineResult = ContractServiceLine.Create(service, quantity, utcNow);
        if (lineResult.IsFailure)
            return lineResult;

        var repriceResult = Reprice(CoursePrice, Discount, [.. _services, lineResult.Value]);

        return repriceResult.IsFailure ? Result.Failure<ContractServiceLine>(repriceResult.Error) : lineResult;
    }

    /// <summary>Takes an additional service off the contract; the price goes down by it.</summary>
    /// <param name="lineId">The line of the service.</param>
    /// <returns>A failure if the contract is not active, there is no such line, or the service has been provided.</returns>
    public Result RemoveService(Guid lineId)
    {
        if (Status != ContractStatus.Active)
            return Result.Failure(DomainErrors.Contract.NotActive);

        var line = _services.FirstOrDefault(service => service.Id == lineId);
        if (line is null)
            return Result.Failure(DomainErrors.Contract.ServiceNotFound);

        if (line.IsProvided)
            return Result.Failure(DomainErrors.Contract.ServiceProvided);

        return Reprice(CoursePrice, Discount, _services.Where(service => service.Id != lineId).ToList());
    }

    /// <summary>Records whether an additional service has been provided. Allowed in any status.</summary>
    /// <param name="lineId">The line of the service.</param>
    /// <param name="isProvided">Whether the school has provided it.</param>
    /// <returns>A failure if there is no such line.</returns>
    public Result MarkServiceProvided(Guid lineId, bool isProvided)
    {
        var line = _services.FirstOrDefault(service => service.Id == lineId);
        if (line is null)
            return Result.Failure(DomainErrors.Contract.ServiceNotFound);

        line.MarkProvided(isProvided);

        return Result.Success();
    }

    /// <summary>
    /// Sets the payment schedule, replacing the one the contract had. The parts must add up to the price, be due one
    /// after another, and none after the end of training.
    /// </summary>
    /// <param name="parts">The parts, in the order they are due, from 1 to <see cref="PaymentScheduleTemplate.MaxParts"/>.</param>
    /// <returns>A failure if the contract is not active or the parts do not make a schedule of this contract.</returns>
    public Result SetSchedule(IReadOnlyList<PlannedInstallment> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);

        if (Status != ContractStatus.Active)
            return Result.Failure(DomainErrors.Contract.NotActive);

        if (parts.Count is 0 or > PaymentScheduleTemplate.MaxParts)
            return Result.Failure(DomainErrors.Contract.SchedulePartCountOutOfRange);

        if (parts.Any(part => !part.Amount.HasSameCurrencyAs(Price)))
            return Result.Failure(DomainErrors.Contract.CurrencyMismatch);

        if (parts.Any(part => !part.Amount.IsPositive))
            return Result.Failure(DomainErrors.Contract.AmountNotPositive);

        if (parts.Zip(parts.Skip(1)).Any(pair => pair.Second.DueDate <= pair.First.DueDate))
            return Result.Failure(DomainErrors.Contract.ScheduleOutOfOrder);

        if (parts[^1].DueDate > EndDate)
            return Result.Failure(DomainErrors.Contract.ScheduleAfterEnd);

        if (parts.Sum(part => part.Amount.Amount) != Price.Amount)
            return Result.Failure(DomainErrors.Contract.ScheduleNotPrice);

        _installments.Clear();
        _installments.AddRange(parts.Select((part, index) => ContractInstallment.Create(index + 1, part)));

        return Result.Success();
    }

    /// <summary>
    /// Works out the state of each part of the schedule on a day. The paid amount covers the parts in the order they are
    /// due; a part not covered in full by its day is overdue.
    /// </summary>
    /// <param name="today">The current day of the school.</param>
    /// <returns>The parts with what is paid of each, in the order they are due; empty without a schedule.</returns>
    public IReadOnlyList<InstallmentState> ScheduleOn(DateOnly today)
    {
        var left = Math.Max(PaidAmount.Amount, 0m);
        var states = new List<InstallmentState>(_installments.Count);
        foreach (var part in _installments.OrderBy(installment => installment.Number))
        {
            var paid = Math.Min(left, part.Amount.Amount);
            left -= paid;
            var isPaid = paid == part.Amount.Amount;
            var daysOverdue = !isPaid && part.DueDate < today ? today.DayNumber - part.DueDate.DayNumber : 0;
            states.Add(new InstallmentState(part, Money.Create(paid, Price.Currency).Value, isPaid, daysOverdue));
        }

        return states;
    }

    /// <summary>
    /// Works out what is overdue on a day: the parts of the schedule not paid by their day, or, without a schedule, the
    /// whole debt, since the whole price is due at the start.
    /// </summary>
    /// <param name="today">The current day of the school.</param>
    /// <returns>The overdue amount, zero when nothing is overdue, and how many days the oldest overdue part is late.</returns>
    public OverdueDebt OverdueOn(DateOnly today)
    {
        if (_installments.Count == 0)
        {
            return Debt.IsPositive
                ? new OverdueDebt(Debt, Math.Max(0, today.DayNumber - StartDate.DayNumber))
                : new OverdueDebt(Money.Zero(Price.Currency), 0);
        }

        var overdue = ScheduleOn(today).Where(state => state.IsOverdue).ToList();

        return new OverdueDebt(
            SumOf(overdue.Select(state => state.Remaining), Price.Currency),
            overdue.Count == 0 ? 0 : overdue.Max(state => state.DaysOverdue));
    }

    /// <summary>Records that the customer was reminded of a part of the schedule on a day.</summary>
    /// <param name="installmentId">The part.</param>
    /// <param name="day">The day of the reminder.</param>
    /// <returns>A failure if the contract has no such part.</returns>
    public Result RecordReminder(Guid installmentId, DateOnly day)
    {
        var part = _installments.FirstOrDefault(installment => installment.Id == installmentId);
        if (part is null)
            return Result.Failure(DomainErrors.Contract.InstallmentNotFound);

        part.MarkReminded(day);

        return Result.Success();
    }

    /// <summary>Records that the curator was told on a day that a part of the schedule is overdue.</summary>
    /// <param name="installmentId">The part.</param>
    /// <param name="day">The day of the report.</param>
    /// <returns>A failure if the contract has no such part.</returns>
    public Result RecordOverdueReport(Guid installmentId, DateOnly day)
    {
        var part = _installments.FirstOrDefault(installment => installment.Id == installmentId);
        if (part is null)
            return Result.Failure(DomainErrors.Contract.InstallmentNotFound);

        part.MarkOverdueReported(day);

        return Result.Success();
    }

    // Puts the price together again from its parts and moves the difference to the end of the schedule.
    /// <summary>
    /// Works out the price of a contract: the course price and the services, less the discount, which reduces the course
    /// alone or, for <see cref="DiscountScope.Everything"/>, the services too.
    /// </summary>
    /// <param name="coursePrice">The price of the course on the contract.</param>
    /// <param name="discount">The discount, if any.</param>
    /// <param name="servicesTotal">The total of the additional services, in the course currency.</param>
    /// <returns>What the discount takes off and the price, or a failure if nothing is left to pay.</returns>
    public static Result<PriceComposition> ComposePrice(Money coursePrice, ContractDiscount? discount, Money servicesTotal)
    {
        ArgumentNullException.ThrowIfNull(coursePrice);
        ArgumentNullException.ThrowIfNull(servicesTotal);

        var discountBase = discount?.Scope == DiscountScope.Everything ? coursePrice + servicesTotal : coursePrice;
        var discountAmount = discount?.ReductionOf(discountBase) ?? Money.Zero(coursePrice.Currency);
        var price = coursePrice + servicesTotal - discountAmount;

        return price.IsPositive
            ? new PriceComposition(discountAmount, price)
            : Result.Failure<PriceComposition>(DomainErrors.Contract.DiscountLeavesNothing);
    }

    private Result Reprice(Money coursePrice, ContractDiscount? discount, IReadOnlyList<ContractServiceLine> services)
    {
        // The currency of a discount in an amount is checked against the contract when it is chosen
        // (Discount.CanBeAppliedTo), since the copy keeps only the value.
        var composition = ComposePrice(coursePrice, discount, SumOf(services, coursePrice.Currency));
        if (composition.IsFailure)
            return composition;

        var (discountAmount, price) = composition.Value;

        var difference = price.Amount - Price.Amount;
        CoursePrice = coursePrice;
        Discount = discount;
        DiscountAmount = discountAmount;
        if (!ReferenceEquals(services, _services))
        {
            var kept = services.ToList();
            _services.Clear();
            _services.AddRange(kept);
        }

        Price = price;
        ShiftScheduleBy(difference);

        return Result.Success();
    }

    // A higher price goes to the last part; a lower one comes off the last parts, dropping those that come to nothing.
    private void ShiftScheduleBy(decimal difference)
    {
        if (difference == 0m || _installments.Count == 0)
            return;

        var ordered = _installments.OrderBy(installment => installment.Number).ToList();
        if (difference > 0m)
        {
            var last = ordered[^1];
            last.ChangeAmount(Money.Create(last.Amount.Amount + difference, Price.Currency).Value);
            return;
        }

        var cut = -difference;
        for (var index = ordered.Count - 1; index >= 0 && cut > 0m; index--)
        {
            var part = ordered[index];
            var taken = Math.Min(cut, part.Amount.Amount);
            cut -= taken;
            if (taken == part.Amount.Amount)
                _installments.Remove(part);
            else
                part.ChangeAmount(Money.Create(part.Amount.Amount - taken, Price.Currency).Value);
        }
    }

    private static Money SumOf(IEnumerable<Money> amounts, Currency currency) =>
        amounts.Aggregate(Money.Zero(currency), (sum, amount) => sum + amount);

    private static Money SumOf(IEnumerable<ContractServiceLine> services, Currency currency) =>
        services.Aggregate(Money.Zero(currency), (sum, line) => sum + line.Total);

    // The course sets the price of theory, or else theory and driving share the price by their hours.
    private static decimal TheoryShareOf(Course course)
    {
        if (course.TheoryPrice is { } theory && course.Price.IsPositive)
            return decimal.Round(theory.Amount / course.Price.Amount, TheoryShareDecimals, MidpointRounding.AwayFromZero);

        var hours = course.TheoryHours + course.PracticeHours;

        return hours == 0
            ? 0.5m
            : decimal.Round((decimal)course.TheoryHours / hours, TheoryShareDecimals, MidpointRounding.AwayFromZero);
    }
}

/// <summary>The price of a contract as composed from its parts.</summary>
/// <param name="DiscountAmount">What the discount takes off.</param>
/// <param name="Price">The price to pay.</param>
public sealed record PriceComposition(Money DiscountAmount, Money Price);

/// <summary>What a contract has overdue on a day.</summary>
/// <param name="Amount">The amount overdue; zero when nothing is.</param>
/// <param name="Days">How many days the oldest overdue part is late; zero when nothing is overdue.</param>
public sealed record OverdueDebt(Money Amount, int Days)
{
    /// <summary>Gets a value indicating whether anything is overdue.</summary>
    public bool IsOverdue => Amount.IsPositive;
}

/// <summary>The state of a part of a contract's payment schedule on a day.</summary>
/// <param name="Installment">The part.</param>
/// <param name="Paid">How much of the part the paid amount covers.</param>
/// <param name="IsPaid">Whether the part is paid in full.</param>
/// <param name="DaysOverdue">How many days the part is overdue; zero when it is paid or not yet due.</param>
public sealed record InstallmentState(ContractInstallment Installment, Money Paid, bool IsPaid, int DaysOverdue)
{
    /// <summary>Gets a value indicating whether the part is overdue.</summary>
    public bool IsOverdue => DaysOverdue > 0;

    /// <summary>Gets what is left to pay of the part.</summary>
    public Money Remaining => Installment.Amount - Paid;
}
