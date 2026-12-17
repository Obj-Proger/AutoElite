using AutoElite.Domain.Enums;

namespace AutoElite.Domain.ValueObjects;

/// <summary>
/// A person named in a contract besides the student: the customer who orders and pays for the training, or the legal
/// representative of a minor student who consents to it. The contract keeps the details as they were given, so that
/// the paper contract and the receipts can be made out to the person.
/// </summary>
/// <remarks>
/// The details are kept flat, so that the persistence layer stores them as one JSON value; <see cref="Name"/> and
/// <see cref="Document"/> put them together again.
/// </remarks>
public sealed class ContractPerson : ValueObject
{
    /// <summary>The longest address.</summary>
    public const int MaxAddressLength = 500;

    /// <summary>Gets the last name.</summary>
    public string LastName { get; }

    /// <summary>Gets the first name.</summary>
    public string FirstName { get; }

    /// <summary>Gets the middle name, if the person has one.</summary>
    public string? MiddleName { get; }

    /// <summary>Gets who the person is to the student.</summary>
    public PersonRelation Relation { get; }

    /// <summary>Gets the phone number in E.164 form, if given.</summary>
    public string? Phone { get; }

    /// <summary>Gets the email address, to which receipts go, if given.</summary>
    public string? Email { get; }

    /// <summary>Gets the kind of the identity document, if one was given.</summary>
    public IdentityDocumentKind? DocumentKind { get; }

    /// <summary>Gets the series and number of the identity document, if one was given.</summary>
    public string? DocumentNumber { get; }

    /// <summary>Gets who issued the identity document, if given.</summary>
    public string? DocumentIssuedBy { get; }

    /// <summary>Gets the day the identity document was issued, if given.</summary>
    public DateOnly? DocumentIssuedOn { get; }

    /// <summary>Gets the code of the office that issued the identity document, if given.</summary>
    public string? DocumentDivisionCode { get; }

    /// <summary>Gets the address of registration, if given.</summary>
    public string? Address { get; }

    /// <summary>Gets a value indicating whether the person is a legal representative of a minor: a parent, an adoptive
    /// parent, a guardian or a trustee.</summary>
    public bool IsLegalRepresentative => IsLegalRepresentativeRelation(Relation);

    /// <summary>Gets the full name.</summary>
    public string Name => MiddleName is null ? $"{LastName} {FirstName}" : $"{LastName} {FirstName} {MiddleName}";

    /// <summary>Gets the identity document, or <see langword="null"/> if none was given.</summary>
    public IdentityDocument? Document => DocumentKind is { } kind && DocumentNumber is { } number
        ? IdentityDocument.Create(kind, number, DocumentIssuedBy, DocumentIssuedOn, DocumentDivisionCode, DateOnly.MaxValue).Value
        : null;

    private ContractPerson(
        string lastName,
        string firstName,
        string? middleName,
        PersonRelation relation,
        string? phone,
        string? email,
        IdentityDocumentKind? documentKind,
        string? documentNumber,
        string? documentIssuedBy,
        DateOnly? documentIssuedOn,
        string? documentDivisionCode,
        string? address)
    {
        LastName = lastName;
        FirstName = firstName;
        MiddleName = middleName;
        Relation = relation;
        Phone = phone;
        Email = email;
        DocumentKind = documentKind;
        DocumentNumber = documentNumber;
        DocumentIssuedBy = documentIssuedBy;
        DocumentIssuedOn = documentIssuedOn;
        DocumentDivisionCode = documentDivisionCode;
        Address = address;
    }

    /// <summary>Validates and creates the details of a person.</summary>
    /// <param name="name">The full name.</param>
    /// <param name="relation">Who the person is to the student.</param>
    /// <param name="phone">The phone number, if given.</param>
    /// <param name="email">The email address, if given.</param>
    /// <param name="document">The identity document, if given.</param>
    /// <param name="address">The address of registration, if given.</param>
    /// <returns>The details, or the first validation failure encountered.</returns>
    public static Result<ContractPerson> Create(
        FullName name, PersonRelation relation, PhoneNumber? phone, Email? email, IdentityDocument? document, string? address)
    {
        ArgumentNullException.ThrowIfNull(name);

        var relationResult = Guard.DefinedEnum(relation, DomainErrors.ContractParty.RelationNotDefined);
        if (relationResult.IsFailure)
            return Result.Failure<ContractPerson>(relationResult.Error);

        var addressResult = Guard.OptionalText(address, MaxAddressLength, DomainErrors.ContractParty.AddressTooLong);
        if (addressResult.IsFailure)
            return Result.Failure<ContractPerson>(addressResult.Error);

        if (phone is null && email is null)
            return Result.Failure<ContractPerson>(DomainErrors.ContractParty.NoContact);

        return new ContractPerson(
            name.LastName,
            name.FirstName,
            name.MiddleName,
            relation,
            phone?.Value,
            email?.Value,
            document?.Kind,
            document?.Number,
            document?.IssuedBy,
            document?.IssuedOn,
            document?.DivisionCode,
            addressResult.Value);
    }

    /// <summary>Tells whether a relation makes a person a legal representative of a minor.</summary>
    /// <param name="relation">The relation to the student.</param>
    /// <returns><see langword="true"/> for a parent, an adoptive parent, a guardian or a trustee.</returns>
    public static bool IsLegalRepresentativeRelation(PersonRelation relation) =>
        relation is PersonRelation.Mother or PersonRelation.Father or PersonRelation.AdoptiveParent
            or PersonRelation.Guardian or PersonRelation.Trustee;

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return LastName;
        yield return FirstName;
        yield return MiddleName;
        yield return Relation;
        yield return Phone;
        yield return Email;
        yield return DocumentKind;
        yield return DocumentNumber;
        yield return DocumentIssuedBy;
        yield return DocumentIssuedOn;
        yield return DocumentDivisionCode;
        yield return Address;
    }
}
