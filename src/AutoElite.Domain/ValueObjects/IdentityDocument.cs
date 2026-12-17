using AutoElite.Domain.Enums;

namespace AutoElite.Domain.ValueObjects;

/// <summary>
/// A document that proves who a person is, as a contract states it: the kind, the series and number, and, when the
/// paper gives them, who issued it, when, and the code of the issuing office.
/// </summary>
public sealed class IdentityDocument : ValueObject
{
    /// <summary>The longest series and number.</summary>
    public const int MaxNumberLength = 50;

    /// <summary>The longest name of the issuing authority.</summary>
    public const int MaxIssuedByLength = 300;

    /// <summary>The longest code of the issuing office.</summary>
    public const int MaxDivisionCodeLength = 20;

    /// <summary>Gets the kind of the document.</summary>
    public IdentityDocumentKind Kind { get; }

    /// <summary>Gets the series and number, as written in the document.</summary>
    public string Number { get; }

    /// <summary>Gets who issued the document, if given.</summary>
    public string? IssuedBy { get; }

    /// <summary>Gets the day the document was issued, if given.</summary>
    public DateOnly? IssuedOn { get; }

    /// <summary>Gets the code of the issuing office, if the document has one.</summary>
    public string? DivisionCode { get; }

    private IdentityDocument(IdentityDocumentKind kind, string number, string? issuedBy, DateOnly? issuedOn, string? divisionCode)
    {
        Kind = kind;
        Number = number;
        IssuedBy = issuedBy;
        IssuedOn = issuedOn;
        DivisionCode = divisionCode;
    }

    /// <summary>Validates and creates a document.</summary>
    /// <param name="kind">The kind of the document.</param>
    /// <param name="number">The series and number. Required.</param>
    /// <param name="issuedBy">Who issued the document, if given.</param>
    /// <param name="issuedOn">The day of issue, if given; not in the future.</param>
    /// <param name="divisionCode">The code of the issuing office, if any.</param>
    /// <param name="today">The current day, to check the day of issue.</param>
    /// <returns>The document, or the first validation failure encountered.</returns>
    public static Result<IdentityDocument> Create(
        IdentityDocumentKind kind, string? number, string? issuedBy, DateOnly? issuedOn, string? divisionCode, DateOnly today)
    {
        var kindResult = Guard.DefinedEnum(kind, DomainErrors.IdentityDocument.KindNotDefined);
        if (kindResult.IsFailure)
            return Result.Failure<IdentityDocument>(kindResult.Error);

        var numberResult = Guard.RequiredText(
            number, MaxNumberLength, DomainErrors.IdentityDocument.NumberEmpty, DomainErrors.IdentityDocument.NumberTooLong);
        if (numberResult.IsFailure)
            return Result.Failure<IdentityDocument>(numberResult.Error);

        var issuedByResult = Guard.OptionalText(issuedBy, MaxIssuedByLength, DomainErrors.IdentityDocument.IssuedByTooLong);
        if (issuedByResult.IsFailure)
            return Result.Failure<IdentityDocument>(issuedByResult.Error);

        var codeResult = Guard.OptionalText(divisionCode, MaxDivisionCodeLength, DomainErrors.IdentityDocument.DivisionCodeTooLong);
        if (codeResult.IsFailure)
            return Result.Failure<IdentityDocument>(codeResult.Error);

        if (issuedOn > today)
            return Result.Failure<IdentityDocument>(DomainErrors.IdentityDocument.IssuedInFuture);

        return new IdentityDocument(kind, numberResult.Value, issuedByResult.Value, issuedOn, codeResult.Value);
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Kind;
        yield return Number;
        yield return IssuedBy;
        yield return IssuedOn;
        yield return DivisionCode;
    }
}
