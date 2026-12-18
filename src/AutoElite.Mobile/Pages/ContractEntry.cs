using System.Windows.Input;

namespace AutoElite.Mobile.Pages;

/// <summary>A contract of the student with the progress of the training and its payments.</summary>
public sealed class ContractEntry
{
    /// <summary>Gets the course of the contract.</summary>
    public required string Course { get; init; }

    /// <summary>Gets the number and the state of the contract.</summary>
    public required string Number { get; init; }

    /// <summary>Gets the driving hours completed out of those of the course.</summary>
    public required string Practice { get; init; }

    /// <summary>Gets the share of the driving hours completed, from 0 to 1.</summary>
    public double PracticeProgress { get; init; }

    /// <summary>Gets the theory lessons attended.</summary>
    public required string Theory { get; init; }

    /// <summary>Gets the quality score of the training, if any lesson was graded.</summary>
    public string? Quality { get; init; }

    /// <summary>Gets a value indicating whether the training has a quality score.</summary>
    public bool HasQuality => Quality is not null;

    /// <summary>Gets what was paid out of the price, and what is still owed.</summary>
    public required string Money { get; init; }

    /// <summary>Gets what is overdue by the payment schedule, such as «Просрочено 21 120 ₽», or <see langword="null"/>.</summary>
    public string? Overdue { get; init; }

    /// <summary>Gets a value indicating whether a part of the schedule is overdue.</summary>
    public bool HasOverdue => Overdue is not null;

    /// <summary>Gets the parts of the payment schedule; none for a contract without one.</summary>
    public IReadOnlyList<SchedulePartEntry> Parts { get; init; } = [];

    /// <summary>Gets the text of the button that pays online, with the amount, such as «Оплатить 21 120 ₽».</summary>
    public string? PayText { get; init; }

    /// <summary>Gets the command that pays online, or <see langword="null"/> when the contract cannot be paid online now.</summary>
    public ICommand? PayCommand { get; init; }

    /// <summary>Gets a value indicating whether the contract can be paid online now.</summary>
    public bool CanPay => PayCommand is not null;

    /// <summary>
    /// Gets how the money is paid: that the page of the payment service opens, or that the school takes it at the
    /// office; <see langword="null"/> when nothing is owed.
    /// </summary>
    public string? PayHint { get; init; }

    /// <summary>Gets a value indicating whether there is a word on paying to show.</summary>
    public bool HasPayHint => PayHint is not null;

    /// <summary>Gets the payments of the contract, the latest first.</summary>
    public IReadOnlyList<PaymentLine> Payments { get; init; } = [];

    /// <summary>Gets a value indicating whether the contract has payments.</summary>
    public bool HasPayments => Payments.Count > 0;
}
