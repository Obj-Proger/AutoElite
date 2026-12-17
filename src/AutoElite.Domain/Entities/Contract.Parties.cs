using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

// The parties of the contract: who orders and pays for the training, and who represents a minor student.
public sealed partial class Contract
{
    /// <summary>
    /// Gets who orders and pays for the training. When it is not the student, the contract has three parties and the
    /// receipts are made out to the customer.
    /// </summary>
    public CustomerKind CustomerKind { get; private set; } = CustomerKind.Student;

    /// <summary>Gets the customer when it is another person, otherwise <see langword="null"/>.</summary>
    public ContractPerson? CustomerPerson { get; private set; }

    /// <summary>Gets the customer when it is an organization, otherwise <see langword="null"/>.</summary>
    public ContractOrganization? CustomerOrganization { get; private set; }

    /// <summary>
    /// Gets the legal representative of a minor student who consents to the contract and to the processing of the
    /// student's personal data, when the customer is not that representative; otherwise <see langword="null"/>.
    /// </summary>
    public ContractPerson? Representative { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the student was under 18 on the day the contract was drawn up, so that a legal
    /// representative had to take part. <see langword="false"/> when the day of birth was not known.
    /// </summary>
    public bool IsStudentMinor { get; private set; }

    /// <summary>
    /// Gets the legal representative of a minor student, whether they are the customer or only consent; otherwise
    /// <see langword="null"/>.
    /// </summary>
    public ContractPerson? LegalRepresentative =>
        CustomerPerson is { IsLegalRepresentative: true } customer && IsStudentMinor ? customer : Representative;

    /// <summary>
    /// Changes who orders and pays for the training, or corrects their details. Allowed in any status, so that the
    /// receipts of a closed contract can still be made out correctly. Whether the student was a minor is worked out
    /// again from the student's date of birth on the day the contract was drawn up, which may have become known since.
    /// </summary>
    /// <param name="parties">The customer and, for a minor student, the representative.</param>
    /// <param name="student">The student of the contract.</param>
    /// <returns>A failure if the parties do not fit together or a minor student is left without a representative.</returns>
    public Result ChangeParties(ContractParties parties, User student)
    {
        ArgumentNullException.ThrowIfNull(student);

        if (student.Id != StudentId)
            return Result.Failure(DomainErrors.Contract.StudentMismatch);

        var wasMinor = IsStudentMinor;
        if (CreatedAtUtc != default)
            IsStudentMinor = student.IsMinorOn(DateOnly.FromDateTime(CreatedAtUtc));

        var result = ApplyParties(parties);
        if (result.IsFailure)
            IsStudentMinor = wasMinor;

        return result;
    }

    private Result ApplyParties(ContractParties parties)
    {
        ArgumentNullException.ThrowIfNull(parties);

        var kindResult = Guard.DefinedEnum(parties.CustomerKind, DomainErrors.ContractParty.CustomerKindNotDefined);
        if (kindResult.IsFailure)
            return Result.Failure(kindResult.Error);

        var fits = parties.CustomerKind switch
        {
            CustomerKind.Person => parties.Person is not null && parties.Organization is null,
            CustomerKind.Organization => parties.Organization is not null && parties.Person is null,
            _ => parties.Person is null && parties.Organization is null
        };
        if (!fits)
            return Result.Failure(DomainErrors.ContractParty.CustomerDetailsMismatch);

        if (parties.Representative is { IsLegalRepresentative: false })
            return Result.Failure(DomainErrors.ContractParty.RepresentativeNotLegal);

        var customerRepresents = parties.Person is { IsLegalRepresentative: true };
        if (!IsStudentMinor && parties.Representative is not null)
            return Result.Failure(DomainErrors.ContractParty.RepresentativeForAdult);

        if (IsStudentMinor && customerRepresents && parties.Representative is not null)
            return Result.Failure(DomainErrors.ContractParty.RepresentativeTwice);

        if (IsStudentMinor && !customerRepresents && parties.Representative is null)
            return Result.Failure(DomainErrors.ContractParty.RepresentativeRequired);

        CustomerKind = parties.CustomerKind;
        CustomerPerson = parties.Person;
        CustomerOrganization = parties.Organization;
        Representative = parties.Representative;

        return Result.Success();
    }
}

/// <summary>
/// Who takes part in a contract besides the school and the student: the customer, and the legal representative of a
/// minor student when the customer is not that representative.
/// </summary>
/// <param name="CustomerKind">Who orders and pays for the training.</param>
/// <param name="Person">The customer when it is another person.</param>
/// <param name="Organization">The customer when it is an organization.</param>
/// <param name="Representative">The legal representative of a minor student who is not the customer.</param>
public sealed record ContractParties(
    CustomerKind CustomerKind,
    ContractPerson? Person = null,
    ContractOrganization? Organization = null,
    ContractPerson? Representative = null)
{
    /// <summary>Gets the parties of a contract that an adult student orders and pays for themselves.</summary>
    public static ContractParties StudentAlone { get; } = new(CustomerKind.Student);
}
