using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A part of a contract's payment schedule: how much is to be paid by which day. Part of the contract aggregate.
/// </summary>
/// <remarks>
/// A part does not record which payments paid it: the contract's paid amount covers the parts in the order they are
/// due (see <see cref="Contract.ScheduleOn"/>), so a payment of any size, and a refund, settle the schedule without
/// being tied to a part. The part remembers when the reminders about it were sent, so that each goes once.
/// </remarks>
public sealed class ContractInstallment : BaseEntity
{
    /// <summary>Gets the number of the part, from 1, in the order the parts are due.</summary>
    public int Number { get; private set; }

    /// <summary>Gets the last day to pay the part.</summary>
    public DateOnly DueDate { get; private set; }

    /// <summary>Gets the amount of the part.</summary>
    public Money Amount { get; private set; } = null!;

    /// <summary>Gets the day the customer was last reminded of the part, if they were.</summary>
    public DateOnly? RemindedOn { get; private set; }

    /// <summary>Gets the day the curator was told the part is overdue, if they were.</summary>
    public DateOnly? OverdueReportedOn { get; private set; }

    private ContractInstallment(Guid id, int number, DateOnly dueDate, Money amount) : base(id)
    {
        Number = number;
        DueDate = dueDate;
        Amount = amount;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private ContractInstallment()
    {
    }

    /// <summary>Creates a part. Called only by the contract, which checks the schedule as a whole.</summary>
    internal static ContractInstallment Create(int number, PlannedInstallment planned) =>
        new(Guid.CreateVersion7(), number, planned.DueDate, planned.Amount);

    /// <summary>Changes the amount when the contract's price changes. Called only by the contract.</summary>
    internal void ChangeAmount(Money amount) => Amount = amount;

    /// <summary>Records that the customer was reminded of the part. Called only by the contract.</summary>
    internal void MarkReminded(DateOnly day) => RemindedOn = day;

    /// <summary>Records that the curator was told the part is overdue. Called only by the contract.</summary>
    internal void MarkOverdueReported(DateOnly day) => OverdueReportedOn = day;
}
