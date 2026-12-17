namespace AutoElite.Application.Contracts;

/// <summary>Turns the parties given in a command into the details a contract keeps, checking each value.</summary>
internal static class ContractPartiesFactory
{
    /// <summary>Creates the parties.</summary>
    /// <param name="input">The parties as given; <see langword="null"/> for the student alone.</param>
    /// <param name="today">The current day of the school, for the dates of documents.</param>
    /// <returns>The parties, or the first failure encountered.</returns>
    public static Result<ContractParties> Create(ContractPartiesData? input, DateOnly today)
    {
        if (input is null)
            return ContractParties.StudentAlone;

        ContractPerson? person = null;
        if (input.Person is { } personInput)
        {
            var personResult = CreatePerson(personInput, today);
            if (personResult.IsFailure)
                return Result.Failure<ContractParties>(personResult.Error);

            person = personResult.Value;
        }

        ContractOrganization? organization = null;
        if (input.Organization is { } organizationInput)
        {
            var organizationResult = CreateOrganization(organizationInput);
            if (organizationResult.IsFailure)
                return Result.Failure<ContractParties>(organizationResult.Error);

            organization = organizationResult.Value;
        }

        ContractPerson? representative = null;
        if (input.Representative is { } representativeInput)
        {
            var representativeResult = CreatePerson(representativeInput, today);
            if (representativeResult.IsFailure)
                return Result.Failure<ContractParties>(representativeResult.Error);

            representative = representativeResult.Value;
        }

        return new ContractParties(input.CustomerKind, person, organization, representative);
    }

    private static Result<ContractPerson> CreatePerson(ContractPersonData input, DateOnly today)
    {
        var nameResult = FullName.Create(input.LastName, input.FirstName, input.MiddleName);
        if (nameResult.IsFailure)
            return Result.Failure<ContractPerson>(nameResult.Error);

        var phoneResult = Optional(input.Phone, PhoneNumber.Create);
        if (phoneResult.IsFailure)
            return Result.Failure<ContractPerson>(phoneResult.Error);

        var emailResult = Optional(input.Email, Email.Create);
        if (emailResult.IsFailure)
            return Result.Failure<ContractPerson>(emailResult.Error);

        IdentityDocument? document = null;
        if (input.DocumentKind is { } kind)
        {
            var documentResult = IdentityDocument.Create(
                kind, input.DocumentNumber, input.DocumentIssuedBy, input.DocumentIssuedOn, input.DocumentDivisionCode, today);
            if (documentResult.IsFailure)
                return Result.Failure<ContractPerson>(documentResult.Error);

            document = documentResult.Value;
        }

        return ContractPerson.Create(nameResult.Value, input.Relation, phoneResult.Value, emailResult.Value, document, input.Address);
    }

    private static Result<ContractOrganization> CreateOrganization(ContractOrganizationData input)
    {
        var emailResult = Optional(input.Email, Email.Create);
        if (emailResult.IsFailure)
            return Result.Failure<ContractOrganization>(emailResult.Error);

        var phoneResult = Optional(input.Phone, PhoneNumber.Create);
        if (phoneResult.IsFailure)
            return Result.Failure<ContractOrganization>(phoneResult.Error);

        return ContractOrganization.Create(
            input.Name, input.TaxNumber, input.RegistrationReasonCode, input.RegistrationNumber, input.LegalAddress,
            input.BankAccount, input.BankCode, input.BankName, input.SignatoryName, input.SignatoryPosition,
            input.SignatoryAuthority, emailResult.Value, phoneResult.Value);
    }

    private static Result<T?> Optional<T>(string? value, Func<string?, Result<T>> create)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Success<T?>(null);

        var result = create(value);

        return result.IsFailure ? Result.Failure<T?>(result.Error) : result.Value;
    }
}
