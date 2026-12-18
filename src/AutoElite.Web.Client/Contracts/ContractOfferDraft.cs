using AutoElite.Client.Api.Models;
using AutoElite.Web.Payments;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Contracts;

/// <summary>
/// What a contract being drawn up agrees besides the course and the dates, as the form holds it: the student's date of
/// birth, who orders and pays, who represents a minor, the discount, the additional services and the payment schedule.
/// </summary>
public sealed class ContractOfferDraft
{
    /// <summary>The age from which a student signs alone.</summary>
    public const int AdultAge = 18;

    /// <summary>Gets or sets the student's date of birth.</summary>
    public DateOnly? BirthDate { get; set; }

    /// <summary>Gets or sets who orders and pays.</summary>
    public CustomerKind Customer { get; set; } = CustomerKind.Student;

    /// <summary>Gets the customer when it is another person.</summary>
    public PartyPersonDraft Person { get; } = new();

    /// <summary>Gets the customer when it is an organization.</summary>
    public PartyOrganizationDraft Organization { get; } = new();

    /// <summary>Gets the legal representative of a minor student who is not the customer.</summary>
    public PartyPersonDraft Representative { get; } = new();

    /// <summary>Gets or sets the discount of the catalog as text, empty for none.</summary>
    public string DiscountId { get; set; } = string.Empty;

    /// <summary>Gets the additional services with their quantities.</summary>
    public List<ServiceLineDraft> Services { get; } = [];

    /// <summary>Gets or sets the template the schedule is planned from, while the schedule is not the manager's own.</summary>
    public Guid? TemplateId { get; set; }

    /// <summary>Gets or sets a value indicating whether the parts are the manager's own rather than a template's.</summary>
    public bool IsCustom { get; set; }

    /// <summary>Gets the parts of the schedule: the template's as planned, or the manager's own.</summary>
    public List<PartDraft> Parts { get; } = [];

    /// <summary>Gets the discount as the API takes it.</summary>
    public Guid? Discount => Guid.TryParse(DiscountId, out var id) ? id : null;

    /// <summary>Gives the age of the student on a day, when the date of birth is known.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The full years, or <see langword="null"/>.</returns>
    public int? AgeOn(DateOnly day)
    {
        if (BirthDate is not { } birth || birth > day)
            return null;

        var age = day.Year - birth.Year;

        return birth.AddYears(age) > day ? age - 1 : age;
    }

    /// <summary>Tells whether the student is a minor on a day.</summary>
    /// <param name="day">The day.</param>
    /// <returns><see langword="true"/> while the student is under 18.</returns>
    public bool IsMinorOn(DateOnly day) => AgeOn(day) is < AdultAge;

    /// <summary>Tells whether the customer represents the student by law: a parent, a guardian or a trustee.</summary>
    public bool CustomerRepresents => Customer == CustomerKind.Person && PricingTexts.IsLegalRepresentative(Person.Relation);

    /// <summary>Tells whether a separate legal representative must sign for a minor student on a day.</summary>
    /// <param name="day">The day the contract is drawn up.</param>
    /// <returns><see langword="true"/> when the student is a minor and the customer does not represent them.</returns>
    public bool NeedsRepresentative(DateOnly day) => IsMinorOn(day) && !CustomerRepresents;

    /// <summary>Gives the sum of the parts of the schedule.</summary>
    public decimal PartsTotal => Parts.Sum(part => part.Amount ?? 0);

    /// <summary>Builds the request that prices the contract and plans its schedule.</summary>
    /// <param name="terms">The course and the dates.</param>
    /// <returns>The request, or <see langword="null"/> while the course or the dates are missing.</returns>
    public QuoteContractQuery? ToQuote(ContractTerms terms)
    {
        ArgumentNullException.ThrowIfNull(terms);

        if (terms.Course is not { } course || terms.StartDate is not { } start || terms.EndDate is not { } end || terms.End <= terms.Start)
            return null;

        return new QuoteContractQuery
        {
            CourseId = course,
            StartDate = start,
            EndDate = end,
            PriceAmount = (double?)terms.Price,
            DiscountId = Discount,
            Services = [.. Services.Select(service => new ContractServiceInput { ServiceId = service.ServiceId, Quantity = service.Quantity ?? 1 })],
            ScheduleTemplateId = TemplateId
        };
    }

    /// <summary>Builds the offer as the API takes it.</summary>
    /// <param name="today">The day the contract is drawn up, which tells whether the student is a minor.</param>
    /// <returns>The offer.</returns>
    public ContractOffer ToOffer(DateOnly today) => new()
    {
        StudentBirthDate = DateOf(BirthDate),
        Parties = ToParties(today),
        DiscountId = Discount,
        Services = [.. Services.Select(service => new ContractServiceInput { ServiceId = service.ServiceId, Quantity = service.Quantity ?? 1 })],
        Schedule = [.. Parts.Select(part => new InstallmentInput { DueDate = DateOf(part.DueDate), Amount = (double?)part.Amount })]
    };

    /// <summary>Builds who orders and pays and who represents a minor, as the API takes it.</summary>
    /// <param name="today">The day that tells whether the student is a minor.</param>
    /// <returns>The parties.</returns>
    public ContractPartiesData ToParties(DateOnly today) => new()
    {
        CustomerKind = Customer,
        Person = Customer == CustomerKind.Person ? Person.ToData() : null,
        Organization = Customer == CustomerKind.Organization ? Organization.ToData() : null,
        Representative = NeedsRepresentative(today) ? Representative.ToData() : null
    };

    /// <summary>Fills the parties in from those a contract has.</summary>
    /// <param name="parties">The parties of the contract.</param>
    public void Fill(ContractPartiesDetails? parties)
    {
        BirthDate = DayOf(parties?.StudentBirthDate);
        Customer = parties?.CustomerKind ?? CustomerKind.Student;
        Person.Fill(parties?.Person);
        Organization.Fill(parties?.Organization);
        Representative.Fill(parties?.Representative);
    }

    /// <summary>Converts a day to the date the API takes.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The date, or <see langword="null"/>.</returns>
    public static Date? DateOf(DateOnly? day) => day is { } value ? new Date(value.Year, value.Month, value.Day) : null;

    /// <summary>Converts a date of the API to a day.</summary>
    /// <param name="date">The date.</param>
    /// <returns>The day, or <see langword="null"/>.</returns>
    public static DateOnly? DayOf(Date? date) => date is { } value ? new DateOnly(value.Year, value.Month, value.Day) : null;

    /// <summary>Gives text that is empty as <see langword="null"/>, trimmed otherwise.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text or <see langword="null"/>.</returns>
    internal static string? OrNull(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

/// <summary>A person on a contract besides the student, as the form holds them.</summary>
public sealed class PartyPersonDraft
{
    /// <summary>Gets or sets the last name.</summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>Gets or sets the first name.</summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>Gets or sets the middle name.</summary>
    public string MiddleName { get; set; } = string.Empty;

    /// <summary>Gets or sets who the person is to the student.</summary>
    public PersonRelation Relation { get; set; } = PersonRelation.Mother;

    /// <summary>Gets or sets the phone.</summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>Gets or sets the e-mail, where receipts go.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the kind of the identity document, if one is given.</summary>
    public IdentityDocumentKind? DocumentKind { get; set; } = IdentityDocumentKind.Passport;

    /// <summary>Gets or sets the series and number of the document.</summary>
    public string DocumentNumber { get; set; } = string.Empty;

    /// <summary>Gets or sets who issued the document.</summary>
    public string DocumentIssuedBy { get; set; } = string.Empty;

    /// <summary>Gets or sets when the document was issued.</summary>
    public DateOnly? DocumentIssuedOn { get; set; }

    /// <summary>Gets or sets the code of the issuing division.</summary>
    public string DocumentDivisionCode { get; set; } = string.Empty;

    /// <summary>Gets or sets the address of registration.</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>Gets the full name, surname first.</summary>
    public string FullName => string.Join(' ', new[] { LastName, FirstName, MiddleName }.Where(part => !string.IsNullOrWhiteSpace(part)));

    /// <summary>Gets a value indicating whether the names and a way to reach the person are given.</summary>
    public bool IsComplete =>
        !string.IsNullOrWhiteSpace(LastName) && !string.IsNullOrWhiteSpace(FirstName)
        && (!string.IsNullOrWhiteSpace(Phone) || !string.IsNullOrWhiteSpace(Email));

    /// <summary>Fills the person in from the details a contract keeps.</summary>
    /// <param name="person">The details, or <see langword="null"/> to leave the person as it is.</param>
    public void Fill(ContractPersonData? person)
    {
        if (person is null)
            return;

        LastName = person.LastName ?? string.Empty;
        FirstName = person.FirstName ?? string.Empty;
        MiddleName = person.MiddleName ?? string.Empty;
        Relation = person.Relation ?? PersonRelation.Mother;
        Phone = person.Phone ?? string.Empty;
        Email = person.Email ?? string.Empty;
        DocumentKind = person.DocumentKind ?? IdentityDocumentKind.Passport;
        DocumentNumber = person.DocumentNumber ?? string.Empty;
        DocumentIssuedBy = person.DocumentIssuedBy ?? string.Empty;
        DocumentIssuedOn = ContractOfferDraft.DayOf(person.DocumentIssuedOn);
        DocumentDivisionCode = person.DocumentDivisionCode ?? string.Empty;
        Address = person.Address ?? string.Empty;
    }

    /// <summary>Builds the person as the API takes them; a document is sent once its number is given.</summary>
    /// <returns>The person.</returns>
    public ContractPersonData ToData()
    {
        var hasDocument = DocumentKind is not null && !string.IsNullOrWhiteSpace(DocumentNumber);

        return new ContractPersonData
        {
            LastName = LastName.Trim(),
            FirstName = FirstName.Trim(),
            MiddleName = ContractOfferDraft.OrNull(MiddleName),
            Relation = Relation,
            Phone = ContractOfferDraft.OrNull(Phone),
            Email = ContractOfferDraft.OrNull(Email),
            DocumentKind = hasDocument ? DocumentKind : null,
            DocumentNumber = hasDocument ? DocumentNumber.Trim() : null,
            DocumentIssuedBy = hasDocument ? ContractOfferDraft.OrNull(DocumentIssuedBy) : null,
            DocumentIssuedOn = hasDocument ? ContractOfferDraft.DateOf(DocumentIssuedOn) : null,
            DocumentDivisionCode = hasDocument ? ContractOfferDraft.OrNull(DocumentDivisionCode) : null,
            Address = ContractOfferDraft.OrNull(Address)
        };
    }
}

/// <summary>An organization that orders and pays for the training, as the form holds it.</summary>
public sealed class PartyOrganizationDraft
{
    /// <summary>Gets or sets the name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the taxpayer number.</summary>
    public string TaxNumber { get; set; } = string.Empty;

    /// <summary>Gets or sets the registration reason code.</summary>
    public string RegistrationReasonCode { get; set; } = string.Empty;

    /// <summary>Gets or sets the state registration number.</summary>
    public string RegistrationNumber { get; set; } = string.Empty;

    /// <summary>Gets or sets the legal address.</summary>
    public string LegalAddress { get; set; } = string.Empty;

    /// <summary>Gets or sets the settlement account.</summary>
    public string BankAccount { get; set; } = string.Empty;

    /// <summary>Gets or sets the identifier of the bank.</summary>
    public string BankCode { get; set; } = string.Empty;

    /// <summary>Gets or sets the name of the bank.</summary>
    public string BankName { get; set; } = string.Empty;

    /// <summary>Gets or sets who signs for the organization.</summary>
    public string SignatoryName { get; set; } = string.Empty;

    /// <summary>Gets or sets the position of the signatory.</summary>
    public string SignatoryPosition { get; set; } = string.Empty;

    /// <summary>Gets or sets on what authority the signatory acts.</summary>
    public string SignatoryAuthority { get; set; } = string.Empty;

    /// <summary>Gets or sets the e-mail for invoices and receipts.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the phone.</summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>Gets a value indicating whether what the contract cannot go without is given.</summary>
    public bool IsComplete =>
        !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(TaxNumber) && !string.IsNullOrWhiteSpace(SignatoryName)
        && !string.IsNullOrWhiteSpace(Email);

    /// <summary>Fills the organization in from the details a contract keeps.</summary>
    /// <param name="organization">The details, or <see langword="null"/> to leave the organization as it is.</param>
    public void Fill(ContractOrganizationData? organization)
    {
        if (organization is null)
            return;

        Name = organization.Name ?? string.Empty;
        TaxNumber = organization.TaxNumber ?? string.Empty;
        RegistrationReasonCode = organization.RegistrationReasonCode ?? string.Empty;
        RegistrationNumber = organization.RegistrationNumber ?? string.Empty;
        LegalAddress = organization.LegalAddress ?? string.Empty;
        BankAccount = organization.BankAccount ?? string.Empty;
        BankCode = organization.BankCode ?? string.Empty;
        BankName = organization.BankName ?? string.Empty;
        SignatoryName = organization.SignatoryName ?? string.Empty;
        SignatoryPosition = organization.SignatoryPosition ?? string.Empty;
        SignatoryAuthority = organization.SignatoryAuthority ?? string.Empty;
        Email = organization.Email ?? string.Empty;
        Phone = organization.Phone ?? string.Empty;
    }

    /// <summary>Builds the organization as the API takes it.</summary>
    /// <returns>The organization.</returns>
    public ContractOrganizationData ToData() => new()
    {
        Name = Name.Trim(),
        TaxNumber = TaxNumber.Trim(),
        RegistrationReasonCode = ContractOfferDraft.OrNull(RegistrationReasonCode),
        RegistrationNumber = ContractOfferDraft.OrNull(RegistrationNumber),
        LegalAddress = ContractOfferDraft.OrNull(LegalAddress),
        BankAccount = ContractOfferDraft.OrNull(BankAccount),
        BankCode = ContractOfferDraft.OrNull(BankCode),
        BankName = ContractOfferDraft.OrNull(BankName),
        SignatoryName = SignatoryName.Trim(),
        SignatoryPosition = ContractOfferDraft.OrNull(SignatoryPosition),
        SignatoryAuthority = ContractOfferDraft.OrNull(SignatoryAuthority),
        Email = ContractOfferDraft.OrNull(Email),
        Phone = ContractOfferDraft.OrNull(Phone)
    };
}

/// <summary>An additional service on a contract being drawn up.</summary>
public sealed class ServiceLineDraft
{
    /// <summary>Gets or sets the service of the catalog.</summary>
    public Guid ServiceId { get; set; }

    /// <summary>Gets or sets how many units.</summary>
    public int? Quantity { get; set; } = 1;
}

/// <summary>A part of a payment schedule being drawn up.</summary>
public sealed class PartDraft
{
    /// <summary>Gets or sets the last day to pay it.</summary>
    public DateOnly? DueDate { get; set; }

    /// <summary>Gets or sets the amount.</summary>
    public decimal? Amount { get; set; }
}
