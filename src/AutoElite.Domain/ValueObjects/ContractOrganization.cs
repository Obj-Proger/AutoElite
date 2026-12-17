namespace AutoElite.Domain.ValueObjects;

/// <summary>
/// An organization that orders and pays for a student's training, as the contract names it: its registration details,
/// its bank details, who signs for it and on what authority, and where its invoices and receipts go.
/// </summary>
/// <remarks>
/// The registration numbers are kept as written, without checking them against one country's rules, because schools
/// work in several countries; the labels on the forms say which number is asked.
/// </remarks>
public sealed class ContractOrganization : ValueObject
{
    /// <summary>The longest name of the organization or of its signatory.</summary>
    public const int MaxNameLength = 300;

    /// <summary>The longest registration number, tax number, account or bank code.</summary>
    public const int MaxCodeLength = 34;

    /// <summary>The longest address.</summary>
    public const int MaxAddressLength = 500;

    /// <summary>The longest name of a bank, position of the signatory, or authority.</summary>
    public const int MaxTextLength = 200;

    /// <summary>Gets the name of the organization.</summary>
    public string Name { get; }

    /// <summary>Gets the taxpayer number (ИНН in Russia).</summary>
    public string TaxNumber { get; }

    /// <summary>Gets the code of the reason for registration (КПП in Russia), if any.</summary>
    public string? RegistrationReasonCode { get; }

    /// <summary>Gets the state registration number (ОГРН in Russia), if given.</summary>
    public string? RegistrationNumber { get; }

    /// <summary>Gets the legal address, if given.</summary>
    public string? LegalAddress { get; }

    /// <summary>Gets the number of the settlement account, if given.</summary>
    public string? BankAccount { get; }

    /// <summary>Gets the identifier of the bank (БИК in Russia, or SWIFT), if given.</summary>
    public string? BankCode { get; }

    /// <summary>Gets the name of the bank, if given.</summary>
    public string? BankName { get; }

    /// <summary>Gets the full name of the person who signs for the organization.</summary>
    public string SignatoryName { get; }

    /// <summary>Gets the position of the signatory, if given.</summary>
    public string? SignatoryPosition { get; }

    /// <summary>Gets on what authority the signatory acts, such as the charter or a power of attorney, if given.</summary>
    public string? SignatoryAuthority { get; }

    /// <summary>Gets the email address for invoices and receipts.</summary>
    public string Email { get; }

    /// <summary>Gets the phone number in E.164 form, if given.</summary>
    public string? Phone { get; }

    private ContractOrganization(
        string name,
        string taxNumber,
        string? registrationReasonCode,
        string? registrationNumber,
        string? legalAddress,
        string? bankAccount,
        string? bankCode,
        string? bankName,
        string signatoryName,
        string? signatoryPosition,
        string? signatoryAuthority,
        string email,
        string? phone)
    {
        Name = name;
        TaxNumber = taxNumber;
        RegistrationReasonCode = registrationReasonCode;
        RegistrationNumber = registrationNumber;
        LegalAddress = legalAddress;
        BankAccount = bankAccount;
        BankCode = bankCode;
        BankName = bankName;
        SignatoryName = signatoryName;
        SignatoryPosition = signatoryPosition;
        SignatoryAuthority = signatoryAuthority;
        Email = email;
        Phone = phone;
    }

    /// <summary>Validates and creates the details of an organization.</summary>
    /// <param name="name">The name. Required.</param>
    /// <param name="taxNumber">The taxpayer number. Required.</param>
    /// <param name="registrationReasonCode">The code of the reason for registration, if any.</param>
    /// <param name="registrationNumber">The state registration number, if given.</param>
    /// <param name="legalAddress">The legal address, if given.</param>
    /// <param name="bankAccount">The settlement account, if given.</param>
    /// <param name="bankCode">The identifier of the bank, if given.</param>
    /// <param name="bankName">The name of the bank, if given.</param>
    /// <param name="signatoryName">Who signs for the organization. Required.</param>
    /// <param name="signatoryPosition">The position of the signatory, if given.</param>
    /// <param name="signatoryAuthority">On what authority the signatory acts, if given.</param>
    /// <param name="email">The email address for invoices and receipts. Required.</param>
    /// <param name="phone">The phone number, if given.</param>
    /// <returns>The details, or the first validation failure encountered.</returns>
    public static Result<ContractOrganization> Create(
        string? name,
        string? taxNumber,
        string? registrationReasonCode,
        string? registrationNumber,
        string? legalAddress,
        string? bankAccount,
        string? bankCode,
        string? bankName,
        string? signatoryName,
        string? signatoryPosition,
        string? signatoryAuthority,
        Email? email,
        PhoneNumber? phone)
    {
        var nameResult = Guard.RequiredText(name, MaxNameLength, DomainErrors.ContractOrganization.NameEmpty, DomainErrors.ContractOrganization.NameTooLong);
        if (nameResult.IsFailure)
            return Result.Failure<ContractOrganization>(nameResult.Error);

        var taxResult = Guard.RequiredText(taxNumber, MaxCodeLength, DomainErrors.ContractOrganization.TaxNumberEmpty, DomainErrors.ContractOrganization.CodeTooLong);
        if (taxResult.IsFailure)
            return Result.Failure<ContractOrganization>(taxResult.Error);

        var codes = new[] { registrationReasonCode, registrationNumber, bankAccount, bankCode }
            .Select(code => Guard.OptionalText(code, MaxCodeLength, DomainErrors.ContractOrganization.CodeTooLong))
            .ToArray();
        if (codes.FirstOrDefault(code => code.IsFailure) is { } badCode)
            return Result.Failure<ContractOrganization>(badCode.Error);

        var addressResult = Guard.OptionalText(legalAddress, MaxAddressLength, DomainErrors.ContractParty.AddressTooLong);
        if (addressResult.IsFailure)
            return Result.Failure<ContractOrganization>(addressResult.Error);

        var texts = new[] { bankName, signatoryPosition, signatoryAuthority }
            .Select(text => Guard.OptionalText(text, MaxTextLength, DomainErrors.ContractOrganization.TextTooLong))
            .ToArray();
        if (texts.FirstOrDefault(text => text.IsFailure) is { } badText)
            return Result.Failure<ContractOrganization>(badText.Error);

        var signatoryResult = Guard.RequiredText(signatoryName, MaxNameLength, DomainErrors.ContractOrganization.SignatoryEmpty, DomainErrors.ContractOrganization.NameTooLong);
        if (signatoryResult.IsFailure)
            return Result.Failure<ContractOrganization>(signatoryResult.Error);

        if (email is null)
            return Result.Failure<ContractOrganization>(DomainErrors.ContractOrganization.EmailMissing);

        return new ContractOrganization(
            nameResult.Value,
            taxResult.Value,
            codes[0].Value,
            codes[1].Value,
            addressResult.Value,
            codes[2].Value,
            codes[3].Value,
            texts[0].Value,
            signatoryResult.Value,
            texts[1].Value,
            texts[2].Value,
            email.Value,
            phone?.Value);
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Name;
        yield return TaxNumber;
        yield return RegistrationReasonCode;
        yield return RegistrationNumber;
        yield return LegalAddress;
        yield return BankAccount;
        yield return BankCode;
        yield return BankName;
        yield return SignatoryName;
        yield return SignatoryPosition;
        yield return SignatoryAuthority;
        yield return Email;
        yield return Phone;
    }
}
