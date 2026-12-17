namespace AutoElite.Application.Contracts;

/// <summary>
/// What is agreed besides the course and the dates when a contract is drawn up: the student's date of birth, who orders
/// and pays, the discount, the additional services and the payment schedule.
/// </summary>
/// <param name="StudentBirthDate">
/// The student's date of birth; required unless the student's profile already has one. It tells whether a legal
/// representative must sign.
/// </param>
/// <param name="Parties">Who orders and pays and who represents a minor; empty when the student does it alone.</param>
/// <param name="DiscountId">A discount of the catalog, if any.</param>
/// <param name="Services">Additional services of the catalog with their quantities, if any.</param>
/// <param name="Schedule">
/// The parts of the payment schedule, adding up to the price; empty to plan it from the school's default template.
/// </param>
public sealed record ContractOffer(
    DateOnly? StudentBirthDate = null,
    ContractPartiesData? Parties = null,
    Guid? DiscountId = null,
    IReadOnlyList<ContractServiceInput>? Services = null,
    IReadOnlyList<InstallmentInput>? Schedule = null);

/// <summary>Who orders and pays for the training and who represents a minor student, as given or read.</summary>
/// <param name="CustomerKind">Who orders and pays.</param>
/// <param name="Person">The customer, when it is another person.</param>
/// <param name="Organization">The customer, when it is an organization.</param>
/// <param name="Representative">The legal representative of a minor student who is not the customer.</param>
public sealed record ContractPartiesData(
    CustomerKind CustomerKind,
    ContractPersonData? Person = null,
    ContractOrganizationData? Organization = null,
    ContractPersonData? Representative = null);

/// <summary>A person on a contract besides the student, as given or read.</summary>
/// <param name="LastName">The last name. Required.</param>
/// <param name="FirstName">The first name. Required.</param>
/// <param name="MiddleName">The middle name, if any.</param>
/// <param name="Relation">Who the person is to the student.</param>
/// <param name="Phone">The phone number; a phone or an email is required.</param>
/// <param name="Email">The email address, where receipts go.</param>
/// <param name="DocumentKind">The kind of identity document, if given.</param>
/// <param name="DocumentNumber">The series and number of the document.</param>
/// <param name="DocumentIssuedBy">Who issued the document.</param>
/// <param name="DocumentIssuedOn">When the document was issued.</param>
/// <param name="DocumentDivisionCode">The code of the issuing division.</param>
/// <param name="Address">The address of registration.</param>
public sealed record ContractPersonData(
    string? LastName,
    string? FirstName,
    string? MiddleName,
    PersonRelation Relation,
    string? Phone,
    string? Email,
    IdentityDocumentKind? DocumentKind = null,
    string? DocumentNumber = null,
    string? DocumentIssuedBy = null,
    DateOnly? DocumentIssuedOn = null,
    string? DocumentDivisionCode = null,
    string? Address = null)
{
    /// <summary>Reads the details a contract keeps of a person.</summary>
    /// <param name="person">The person, or <see langword="null"/>.</param>
    /// <returns>The details, or <see langword="null"/> for no person.</returns>
    public static ContractPersonData? From(ContractPerson? person) =>
        person is null
            ? null
            : new ContractPersonData(
                person.LastName, person.FirstName, person.MiddleName, person.Relation, person.Phone, person.Email,
                person.DocumentKind, person.DocumentNumber, person.DocumentIssuedBy, person.DocumentIssuedOn,
                person.DocumentDivisionCode, person.Address);
}

/// <summary>An organization that orders and pays for the training, as given or read.</summary>
/// <param name="Name">The name. Required.</param>
/// <param name="TaxNumber">The taxpayer number. Required.</param>
/// <param name="RegistrationReasonCode">The registration reason code, if any.</param>
/// <param name="RegistrationNumber">The state registration number, if given.</param>
/// <param name="LegalAddress">The legal address, if given.</param>
/// <param name="BankAccount">The settlement account, if given.</param>
/// <param name="BankCode">The identifier of the bank, if given.</param>
/// <param name="BankName">The name of the bank, if given.</param>
/// <param name="SignatoryName">Who signs for the organization. Required.</param>
/// <param name="SignatoryPosition">The position of the signatory, if given.</param>
/// <param name="SignatoryAuthority">On what authority the signatory acts, if given.</param>
/// <param name="Email">The email address for invoices and receipts. Required.</param>
/// <param name="Phone">The phone number, if given.</param>
public sealed record ContractOrganizationData(
    string? Name,
    string? TaxNumber,
    string? RegistrationReasonCode,
    string? RegistrationNumber,
    string? LegalAddress,
    string? BankAccount,
    string? BankCode,
    string? BankName,
    string? SignatoryName,
    string? SignatoryPosition,
    string? SignatoryAuthority,
    string? Email,
    string? Phone)
{
    /// <summary>Reads the details a contract keeps of an organization.</summary>
    /// <param name="organization">The organization, or <see langword="null"/>.</param>
    /// <returns>The details, or <see langword="null"/> for no organization.</returns>
    public static ContractOrganizationData? From(ContractOrganization? organization) =>
        organization is null
            ? null
            : new ContractOrganizationData(
                organization.Name, organization.TaxNumber, organization.RegistrationReasonCode,
                organization.RegistrationNumber, organization.LegalAddress, organization.BankAccount, organization.BankCode,
                organization.BankName, organization.SignatoryName, organization.SignatoryPosition,
                organization.SignatoryAuthority, organization.Email, organization.Phone);
}

/// <summary>An additional service of the catalog to put on a contract.</summary>
/// <param name="ServiceId">The service.</param>
/// <param name="Quantity">How many units, from 1 to 1000.</param>
public sealed record ContractServiceInput(Guid ServiceId, int Quantity);

/// <summary>A part of a payment schedule, as given in a command.</summary>
/// <param name="DueDate">The last day to pay the part.</param>
/// <param name="Amount">The amount, in the contract currency.</param>
public sealed record InstallmentInput(DateOnly DueDate, decimal Amount);
