using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>The contract a manager records a payment towards, passed to the page of the payment.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="Title">The number and the course of the contract, shown at the top of the page.</param>
/// <param name="Currency">The ISO 4217 code of the currency of the contract.</param>
/// <param name="Debt">The amount still owed, which the page offers as the amount when the contract has no schedule.</param>
/// <param name="Amounts">
/// The amounts the payment schedule suggests, such as what is overdue or the next part, the first one taken at once;
/// none for a contract without a schedule.
/// </param>
public sealed record PaymentRequest(Guid ContractId, string Title, string? Currency, double Debt, IReadOnlyList<PaymentAmount>? Amounts = null);

/// <summary>An amount to take that the payment schedule suggests.</summary>
/// <param name="Name">What it is, with the sum, such as «2 часть · 21 120 ₽».</param>
/// <param name="Amount">The sum.</param>
/// <param name="Purpose">What the payment is for when it is this amount, such as «Оплата обучения, 2 часть».</param>
public sealed record PaymentAmount(string Name, double Amount, string Purpose)
{
    /// <summary>Makes the amounts the payment schedule of a contract suggests.</summary>
    /// <param name="money">The money of the contract.</param>
    /// <param name="debt">What is still owed.</param>
    /// <returns>
    /// What is overdue when more than one part is, each unpaid part with what is left of it, and the whole debt when
    /// it differs from them; none without a schedule.
    /// </returns>
    public static IReadOnlyList<PaymentAmount> Of(ContractMoneyDetails? money, double debt)
    {
        var unpaid = SchedulePartEntry.Unpaid(money).ToList();
        if (unpaid.Count == 0 || debt <= 0)
            return [];

        var currency = money?.Currency;
        var purpose = AppTexts.Get("Payment.DefaultPurpose");
        var amounts = new List<PaymentAmount>();
        var overdue = unpaid.Where(part => part.DaysOverdue is > 0).ToList();
        if (overdue.Count > 1)
        {
            var sum = Math.Min(overdue.Sum(SchedulePartEntry.Left), debt);
            amounts.Add(new PaymentAmount(
                AppTexts.Format("Payment.OverdueChoice", ContractsViewModel.MoneyOf(sum, currency)), sum, purpose));
        }

        foreach (var part in unpaid)
        {
            var left = Math.Min(SchedulePartEntry.Left(part), debt);
            if (left <= 0)
                continue;

            var number = part.Number ?? 0;
            amounts.Add(new PaymentAmount(
                AppTexts.Format("Payment.PartChoice", number, ContractsViewModel.MoneyOf(left, currency)),
                left,
                AppTexts.Format("Payment.PartPurpose", purpose, number)));
        }

        if (amounts.All(amount => Math.Abs(amount.Amount - debt) > 0.005))
            amounts.Add(new PaymentAmount(AppTexts.Format("Payment.AllChoice", ContractsViewModel.MoneyOf(debt, currency)), debt, purpose));

        return amounts;
    }
}
