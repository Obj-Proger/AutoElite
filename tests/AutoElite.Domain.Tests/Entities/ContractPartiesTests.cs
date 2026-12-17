using static AutoElite.Domain.Tests.Entities.ContractFixture35;

namespace AutoElite.Domain.Tests.Entities;

public class ContractPartiesTests
{
    private static readonly DateOnly _minorBirthDate = new(2010, 5, 20);
    private static readonly DateOnly _adultBirthDate = new(1995, 5, 20);

    private static Result<Contract> Create(User student, ContractParties? parties) =>
        Contract.Create("AE-1", student, NewCourse(), Of(60000m), Transmission.Manual, null, Start, End, Now, parties);

    private static ContractOrganization Company() =>
        ContractOrganization.Create(
            "Vector LLC", "7701234567", null, null, null, null, null, null, "Petrov P. P.", "Director", "Charter",
            Email.Create("office@vector.example").Value, null).Value;

    [Fact]
    public void Create_AdultAlone_IsStudentCustomer()
    {
        var contract = Create(NewStudent(_adultBirthDate), null).Value;

        contract.CustomerKind.Should().Be(CustomerKind.Student);
        contract.IsStudentMinor.Should().BeFalse();
        contract.LegalRepresentative.Should().BeNull();
    }

    [Fact]
    public void Create_MinorAlone_RequiresRepresentative()
    {
        Create(NewStudent(_minorBirthDate), null).Error.Should().Be(DomainErrors.ContractParty.RepresentativeRequired);
    }

    [Fact]
    public void Create_MinorWithParentAsCustomer_ParentIsLegalRepresentative()
    {
        var parent = Parent();

        var contract = Create(NewStudent(_minorBirthDate), new ContractParties(CustomerKind.Person, parent)).Value;

        contract.IsStudentMinor.Should().BeTrue();
        contract.LegalRepresentative.Should().Be(parent);
    }

    [Fact]
    public void Create_MinorWithOrganizationAndRepresentative_Succeeds()
    {
        var parties = new ContractParties(CustomerKind.Organization, Organization: Company(), Representative: Parent(PersonRelation.Guardian));

        var contract = Create(NewStudent(_minorBirthDate), parties).Value;

        contract.CustomerOrganization!.Name.Should().Be("Vector LLC");
        contract.LegalRepresentative!.Relation.Should().Be(PersonRelation.Guardian);
    }

    [Fact]
    public void Create_RelativeAsRepresentative_Fails()
    {
        var parties = new ContractParties(CustomerKind.Student, Representative: Parent(PersonRelation.Relative));

        Create(NewStudent(_minorBirthDate), parties).Error.Should().Be(DomainErrors.ContractParty.RepresentativeNotLegal);
    }

    [Fact]
    public void Create_RepresentativeForAdult_Fails()
    {
        var parties = new ContractParties(CustomerKind.Student, Representative: Parent());

        Create(NewStudent(_adultBirthDate), parties).Error.Should().Be(DomainErrors.ContractParty.RepresentativeForAdult);
    }

    [Fact]
    public void Create_ParentCustomerAndAnotherRepresentative_Fails()
    {
        var parties = new ContractParties(CustomerKind.Person, Parent(), Representative: Parent(PersonRelation.Father));

        Create(NewStudent(_minorBirthDate), parties).Error.Should().Be(DomainErrors.ContractParty.RepresentativeTwice);
    }

    [Fact]
    public void Create_DetailsNotMatchingKind_Fails()
    {
        Create(NewStudent(_adultBirthDate), new ContractParties(CustomerKind.Person))
            .Error.Should().Be(DomainErrors.ContractParty.CustomerDetailsMismatch);
        Create(NewStudent(_adultBirthDate), new ContractParties(CustomerKind.Student, Organization: Company()))
            .Error.Should().Be(DomainErrors.ContractParty.CustomerDetailsMismatch);
        Create(NewStudent(_adultBirthDate), new ContractParties((CustomerKind)99))
            .Error.Should().Be(DomainErrors.ContractParty.CustomerKindNotDefined);
    }

    [Fact]
    public void ChangeParties_ReplacesCustomer()
    {
        var student = NewStudent(_adultBirthDate);
        var contract = Create(student, null).Value;

        contract.ChangeParties(new ContractParties(CustomerKind.Organization, Organization: Company()), student).IsSuccess.Should().BeTrue();
        contract.ChangeParties(ContractParties.StudentAlone, NewStudent()).Error.Should().Be(DomainErrors.Contract.StudentMismatch);

        contract.CustomerKind.Should().Be(CustomerKind.Organization);
        contract.CustomerPerson.Should().BeNull();
    }

    [Fact]
    public void ContractPerson_WithoutContact_Fails()
    {
        ContractPerson.Create(FullName.Create("Ivanova", "Elena").Value, PersonRelation.Mother, null, null, null, null)
            .Error.Should().Be(DomainErrors.ContractParty.NoContact);
    }

    [Fact]
    public void IdentityDocument_IssuedInFuture_Fails()
    {
        IdentityDocument.Create(IdentityDocumentKind.Passport, "4510 123456", null, Today.AddDays(1), null, Today)
            .Error.Should().Be(DomainErrors.IdentityDocument.IssuedInFuture);
    }

    [Fact]
    public void ContractOrganization_WithoutEmail_Fails()
    {
        ContractOrganization.Create("Vector LLC", "7701234567", null, null, null, null, null, null, "Petrov", null, null, null, null)
            .Error.Should().Be(DomainErrors.ContractOrganization.EmailMissing);
    }
}
