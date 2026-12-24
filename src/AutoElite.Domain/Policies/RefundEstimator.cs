using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Policies;

/// <summary>
/// Works out a hint of how much of a contract's paid amount can be returned: what was paid, less the theory attended,
/// the driving done and the services provided, each at the contract's prices after its discount.
/// </summary>
/// <remarks>
/// The hint only helps the manager: the amount returned is the manager's decision, and the school may keep the costs
/// it actually had.
/// </remarks>
public static class RefundEstimator
{
    /// <summary>Works out the hint.</summary>
    /// <param name="contract">The contract.</param>
    /// <param name="attendedTheoryLessons">The theory lessons the student attended.</param>
    /// <param name="plannedTheoryLessons">The theory lessons of the course; when unknown, attended lessons count as all of them.</param>
    /// <param name="coursePracticeHours">The practice hours of the course.</param>
    /// <returns>The hint.</returns>
    public static RefundEstimate Estimate(
        Contract contract, int attendedTheoryLessons, int plannedTheoryLessons, int coursePracticeHours)
    {
        ArgumentNullException.ThrowIfNull(contract);

        var currency = contract.Price.Currency;
        var fullPrice = contract.CoursePrice.Amount + contract.ServicesTotal.Amount;

        // The share of the list price that is actually charged; an all-inclusive discount reduces services too.
        var courseFactor = contract.Discount?.Scope == DiscountScope.Everything
            ? Ratio(contract.Price.Amount, fullPrice)
            : Ratio(contract.CoursePrice.Amount - contract.DiscountAmount.Amount, contract.CoursePrice.Amount);
        var servicesFactor = contract.Discount?.Scope == DiscountScope.Everything ? courseFactor : 1m;

        var coursePrice = contract.CoursePrice.Amount * courseFactor;
        var theoryPrice = Round(coursePrice * contract.TheoryShare, currency);
        var practicePrice = Round(coursePrice - theoryPrice, currency);

        var attended = Math.Max(0, attendedTheoryLessons);
        var planned = Math.Max(attended, plannedTheoryLessons);
        var theoryUsed = planned == 0 ? 0m : Round(theoryPrice * attended / planned, currency);

        // Hours written off for missed lessons are spent as well: the instructor and the vehicle waited for the student.
        var practiceDone = Math.Max(0m, contract.CompletedPracticeHours + contract.BurnedPracticeHours);
        var practiceUsed = coursePracticeHours <= 0
            ? 0m
            : Round(practicePrice * Math.Min(practiceDone, coursePracticeHours) / coursePracticeHours, currency);

        var servicesUsed = Round(
            contract.Services.Where(line => line.IsProvided).Sum(line => line.Total.Amount) * servicesFactor, currency);

        var paid = contract.PaidAmount.Amount;
        var refundable = Math.Clamp(paid - theoryUsed - practiceUsed - servicesUsed, 0m, paid);

        return new RefundEstimate(
            contract.PaidAmount,
            new RefundEstimatePart(Money(theoryPrice, currency), attended, planned, Money(theoryUsed, currency)),
            new RefundEstimatePart(Money(practicePrice, currency), practiceDone, coursePracticeHours, Money(practiceUsed, currency)),
            Money(servicesUsed, currency),
            Money(refundable, currency));
    }

    private static decimal Ratio(decimal part, decimal whole) => whole <= 0m ? 1m : Math.Clamp(part / whole, 0m, 1m);

    private static decimal Round(decimal amount, Currency currency) =>
        decimal.Round(amount, currency.MinorUnits, MidpointRounding.AwayFromZero);

    private static Money Money(decimal amount, Currency currency) => ValueObjects.Money.Create(amount, currency).Value;
}

/// <summary>A hint of how much of a contract's paid amount can be returned.</summary>
/// <param name="Paid">What was paid and not yet returned.</param>
/// <param name="Theory">The theory: its price on the contract, the lessons attended out of the course's, and their cost.</param>
/// <param name="Practice">The driving: its price on the contract, the hours driven and written off out of the course's, and their cost.</param>
/// <param name="ServicesProvided">The cost of the additional services already provided.</param>
/// <param name="Refundable">What can be returned: the paid amount less the three costs, never below zero.</param>
public sealed record RefundEstimate(
    Money Paid, RefundEstimatePart Theory, RefundEstimatePart Practice, Money ServicesProvided, Money Refundable);

/// <summary>A part of the course in a refund hint.</summary>
/// <param name="Price">The price of the part on the contract, after its discount.</param>
/// <param name="Done">The lessons attended or hours driven.</param>
/// <param name="Total">The lessons or hours of the course.</param>
/// <param name="Used">The cost of what was done.</param>
public sealed record RefundEstimatePart(Money Price, decimal Done, decimal Total, Money Used);
