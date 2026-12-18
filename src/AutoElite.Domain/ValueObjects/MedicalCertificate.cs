namespace AutoElite.Domain.ValueObjects;

/// <summary>
/// The medical certificate a student needs to drive and to take the exam in the traffic police: its number, the
/// licence categories it allows, when it was issued and until when it is valid, and, if attached, its scan.
/// </summary>
/// <remarks>The certificate is usually valid for a year; the date of the end is written as the paper gives it.</remarks>
public sealed class MedicalCertificate : ValueObject
{
    /// <summary>The longest number.</summary>
    public const int MaxNumberLength = 50;

    /// <summary>The longest list of categories.</summary>
    public const int MaxCategoriesLength = 50;

    /// <summary>How long a certificate is usually valid, in years; the end suggested from the day of issue.</summary>
    public const int UsualValidityYears = 1;

    /// <summary>The longest a certificate can be valid, in years.</summary>
    public const int MaxValidityYears = 10;

    /// <summary>Gets the number of the certificate.</summary>
    public string Number { get; }

    /// <summary>Gets the licence categories the certificate allows, as written in it, if given.</summary>
    public string? Categories { get; }

    /// <summary>Gets the day the certificate was issued.</summary>
    public DateOnly IssuedOn { get; }

    /// <summary>Gets the last day the certificate is valid.</summary>
    public DateOnly ValidUntil { get; }

    /// <summary>Gets the scan of the certificate among the student's documents, if attached.</summary>
    public Guid? DocumentId { get; }

    private MedicalCertificate(string number, string? categories, DateOnly issuedOn, DateOnly validUntil, Guid? documentId)
    {
        Number = number;
        Categories = categories;
        IssuedOn = issuedOn;
        ValidUntil = validUntil;
        DocumentId = documentId;
    }

    /// <summary>Validates and creates a certificate.</summary>
    /// <param name="number">The number. Required.</param>
    /// <param name="categories">The licence categories, if given.</param>
    /// <param name="issuedOn">The day of issue; not in the future.</param>
    /// <param name="validUntil">
    /// The last day the certificate is valid; after the day of issue and at most <see cref="MaxValidityYears"/> later.
    /// </param>
    /// <param name="documentId">The scan among the student's documents, if attached.</param>
    /// <param name="today">The current day, to check the day of issue.</param>
    /// <returns>The certificate, or the first validation failure encountered.</returns>
    public static Result<MedicalCertificate> Create(
        string? number, string? categories, DateOnly issuedOn, DateOnly validUntil, Guid? documentId, DateOnly today)
    {
        var numberResult = Guard.RequiredText(
            number, MaxNumberLength, DomainErrors.MedicalCertificate.NumberEmpty, DomainErrors.MedicalCertificate.NumberTooLong);
        if (numberResult.IsFailure)
            return Result.Failure<MedicalCertificate>(numberResult.Error);

        var categoriesResult = Guard.OptionalText(categories, MaxCategoriesLength, DomainErrors.MedicalCertificate.CategoriesTooLong);
        if (categoriesResult.IsFailure)
            return Result.Failure<MedicalCertificate>(categoriesResult.Error);

        if (issuedOn > today)
            return Result.Failure<MedicalCertificate>(DomainErrors.MedicalCertificate.IssuedInFuture);

        if (validUntil <= issuedOn || validUntil > issuedOn.AddYears(MaxValidityYears))
            return Result.Failure<MedicalCertificate>(DomainErrors.MedicalCertificate.ValidityOutOfRange);

        if (documentId == Guid.Empty)
            return Result.Failure<MedicalCertificate>(DomainErrors.MedicalCertificate.DocumentIdEmpty);

        return new MedicalCertificate(numberResult.Value, categoriesResult.Value, issuedOn, validUntil, documentId);
    }

    /// <summary>Tells whether the certificate is valid on a day.</summary>
    /// <param name="day">The day.</param>
    /// <returns><see langword="true"/> from the day of issue up to and including the last valid day.</returns>
    public bool IsValidOn(DateOnly day) => day >= IssuedOn && day <= ValidUntil;

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Number;
        yield return Categories;
        yield return IssuedOn;
        yield return ValidUntil;
        yield return DocumentId;
    }
}
