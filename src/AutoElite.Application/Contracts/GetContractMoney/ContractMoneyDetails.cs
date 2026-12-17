namespace AutoElite.Application.Contracts.GetContractMoney;

/// <summary>
/// The money of a contract: how its price is made up, its payment schedule with what is paid of each part, who orders
/// and pays, and whether the student can pay online.
/// </summary>
/// <param name="ContractId">The contract.</param>
/// <param name="Number">The number of the contract.</param>
/// <param name="Status">The status of the contract.</param>
/// <param name="Currency">The currency.</param>
/// <param name="CoursePrice">The price of the course on the contract.</param>
/// <param name="Discount">The discount, if any.</param>
/// <param name="DiscountAmount">What the discount takes off.</param>
/// <param name="Services">The additional services.</param>
/// <param name="ServicesTotal">The total of the services.</param>
/// <param name="Price">The price to pay.</param>
/// <param name="PaidAmount">What has been paid and not returned.</param>
/// <param name="DebtAmount">What is left to pay.</param>
/// <param name="Schedule">The parts of the payment schedule, in the order they are due; empty for a contract without one.</param>
/// <param name="Parties">Who orders and pays and who represents a minor student.</param>
/// <param name="TheoryShare">The share of the course price that is theory, from 0 to 1.</param>
/// <param name="CanPayOnline">Whether the student can pay online now.</param>
public sealed record ContractMoneyDetails(
    Guid ContractId,
    string Number,
    ContractStatus Status,
    string Currency,
    decimal CoursePrice,
    ContractDiscountDetails? Discount,
    decimal DiscountAmount,
    IReadOnlyList<ContractServiceDetails> Services,
    decimal ServicesTotal,
    decimal Price,
    decimal PaidAmount,
    decimal DebtAmount,
    IReadOnlyList<InstallmentDetails> Schedule,
    ContractPartiesDetails Parties,
    decimal TheoryShare,
    bool CanPayOnline);

/// <summary>The discount of a contract, as it was when it was given.</summary>
/// <param name="DiscountId">The discount of the catalog.</param>
/// <param name="Name">The name.</param>
/// <param name="Kind">How it reduces the price.</param>
/// <param name="Value">The percentage or the amount.</param>
/// <param name="Scope">What it reduces.</param>
public sealed record ContractDiscountDetails(Guid DiscountId, string Name, DiscountKind Kind, decimal Value, DiscountScope Scope);

/// <summary>An additional service on a contract.</summary>
/// <param name="LineId">The line.</param>
/// <param name="ServiceId">The service of the catalog.</param>
/// <param name="Name">The name, as it was when added.</param>
/// <param name="Unit">What the price is for.</param>
/// <param name="UnitPrice">The price of one unit.</param>
/// <param name="Quantity">How many units.</param>
/// <param name="Total">The price of the line.</param>
/// <param name="IsProvided">Whether the school has provided it.</param>
public sealed record ContractServiceDetails(
    Guid LineId, Guid ServiceId, string Name, ServiceUnit Unit, decimal UnitPrice, int Quantity, decimal Total, bool IsProvided);

/// <summary>A part of a payment schedule with what is paid of it.</summary>
/// <param name="InstallmentId">The part.</param>
/// <param name="Number">The number of the part, from 1.</param>
/// <param name="DueDate">The last day to pay it.</param>
/// <param name="Amount">The amount of the part.</param>
/// <param name="PaidAmount">How much of it is paid.</param>
/// <param name="IsPaid">Whether it is paid in full.</param>
/// <param name="DaysOverdue">How many days it is overdue; 0 when it is not.</param>
/// <param name="RemindedOn">The day the customer was last reminded of it, if ever.</param>
public sealed record InstallmentDetails(
    Guid InstallmentId, int Number, DateOnly DueDate, decimal Amount, decimal PaidAmount, bool IsPaid, int DaysOverdue, DateOnly? RemindedOn)
{
    /// <summary>Creates the details of a part from its state.</summary>
    /// <param name="state">The state of the part on a day.</param>
    /// <returns>The details.</returns>
    public static InstallmentDetails From(InstallmentState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var part = state.Installment;

        return new InstallmentDetails(
            part.Id, part.Number, part.DueDate, part.Amount.Amount, state.Paid.Amount, state.IsPaid, state.DaysOverdue, part.RemindedOn);
    }
}

/// <summary>Who takes part in a contract besides the school and the student.</summary>
/// <param name="CustomerKind">Who orders and pays.</param>
/// <param name="Person">The customer, when it is another person.</param>
/// <param name="Organization">The customer, when it is an organization.</param>
/// <param name="Representative">The legal representative who is not the customer, if any.</param>
/// <param name="IsStudentMinor">Whether the student was a minor when the contract was drawn up.</param>
/// <param name="StudentBirthDate">The student's date of birth, if known.</param>
public sealed record ContractPartiesDetails(
    CustomerKind CustomerKind,
    ContractPersonData? Person,
    ContractOrganizationData? Organization,
    ContractPersonData? Representative,
    bool IsStudentMinor,
    DateOnly? StudentBirthDate);
