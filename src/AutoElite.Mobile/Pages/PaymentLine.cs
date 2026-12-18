using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A payment of a contract as the student sees it: a line with its day, amount, purpose and state, and a mark of that
/// state, a check for money received, a clock for a payment that waits to be confirmed and a cross for one that was
/// cancelled or refunded.
/// </summary>
public sealed class PaymentLine
{
    /// <summary>Gets the line of the payment.</summary>
    public required string Text { get; init; }

    /// <summary>Gets the name of the icon that marks the state of the payment.</summary>
    public required string Icon { get; init; }

    /// <summary>Gets the tone of the mark.</summary>
    public StatusTone Tone { get; init; }

    /// <summary>Makes the line of a payment.</summary>
    /// <param name="payment">The payment.</param>
    /// <returns>The line.</returns>
    public static PaymentLine Of(PaymentItem payment) => new()
    {
        Text = ContractsViewModel.Payment(payment),
        Icon = payment.Status switch
        {
            PaymentStatus.Confirmed => "check",
            PaymentStatus.Registered => "clock",
            _ => "x"
        },
        Tone = payment.Status switch
        {
            PaymentStatus.Confirmed => StatusTone.Success,
            PaymentStatus.Registered => StatusTone.Warning,
            _ => StatusTone.Neutral
        }
    };
}
