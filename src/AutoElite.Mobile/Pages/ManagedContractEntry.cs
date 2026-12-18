using System.Windows.Input;

namespace AutoElite.Mobile.Pages;

/// <summary>A contract of a student for a manager: its money first, then the progress of the training and its payments.</summary>
public sealed class ManagedContractEntry
{
    /// <summary>Gets the course with the category or the gearbox.</summary>
    public required string Course { get; init; }

    /// <summary>Gets the number, the state and the dates of the contract.</summary>
    public required string Number { get; init; }

    /// <summary>Gets what was paid out of the price, and what is still owed.</summary>
    public required string Money { get; init; }

    /// <summary>Gets a value indicating whether the student still owes money on the contract.</summary>
    public bool HasDebt { get; init; }

    /// <summary>Gets what is overdue by the payment schedule, such as «Просрочено 21 120 ₽», or <see langword="null"/>.</summary>
    public string? Overdue { get; init; }

    /// <summary>Gets a value indicating whether a part of the schedule is overdue.</summary>
    public bool HasOverdue => Overdue is not null;

    /// <summary>Gets the parts of the payment schedule; none for a contract without one.</summary>
    public IReadOnlyList<SchedulePartEntry> Parts { get; init; } = [];

    /// <summary>Gets the driving hours completed out of those of the course.</summary>
    public required string Practice { get; init; }

    /// <summary>Gets the share of the driving hours completed, from 0 to 1.</summary>
    public double PracticeProgress { get; init; }

    /// <summary>Gets the theory lessons attended, with the group if the contract is enrolled in one.</summary>
    public required string Theory { get; init; }

    /// <summary>Gets the payments of the contract, the latest first.</summary>
    public IReadOnlyList<PaymentEntry> Payments { get; init; } = [];

    /// <summary>Gets a value indicating whether the contract has payments.</summary>
    public bool HasPayments => Payments.Count > 0;

    /// <summary>Gets the command that records a payment towards the contract, or <see langword="null"/> for a closed one.</summary>
    public ICommand? AddPaymentCommand { get; init; }

    /// <summary>Gets a value indicating whether a payment can be recorded towards the contract.</summary>
    public bool CanAddPayment => AddPaymentCommand is not null;

    /// <summary>
    /// Gets the command that reminds the customer of the part of the schedule that is due, or <see langword="null"/>
    /// when nothing is due.
    /// </summary>
    public ICommand? RemindCommand { get; init; }

    /// <summary>Gets a value indicating whether the customer can be reminded of a payment.</summary>
    public bool CanRemind => RemindCommand is not null;
}
