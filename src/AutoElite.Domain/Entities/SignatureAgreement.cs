namespace AutoElite.Domain.Entities;

/// <summary>
/// A published edition of the agreement on the simple electronic signature (63-FZ, part 2 of article 6 and article 9):
/// what the key of the signature is and how a signed document is told apart. An edition is never changed: publishing a
/// new text adds the next edition, which users accept anew, and every acceptance keeps pointing at the text the user read.
/// </summary>
public sealed class SignatureAgreement : AuditableEntity
{
    /// <summary>The longest text of an edition.</summary>
    public const int MaxTextLength = 50_000;

    /// <summary>The number of the first edition a school publishes; each later one is one more.</summary>
    public const int FirstEdition = 1;

    /// <summary>Gets the number of the edition, from <see cref="FirstEdition"/>.</summary>
    public int Edition { get; private set; }

    /// <summary>Gets the text of the agreement, plain text with paragraphs separated by blank lines.</summary>
    public string Text { get; private set; } = null!;

    /// <summary>Gets when the edition was published, in UTC.</summary>
    public DateTime PublishedAtUtc { get; private set; }

    private SignatureAgreement(Guid id, int edition, string text, DateTime publishedAtUtc) : base(id)
    {
        Edition = edition;
        Text = text;
        PublishedAtUtc = publishedAtUtc;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private SignatureAgreement()
    {
    }

    /// <summary>Publishes the first edition of the agreement, or the edition after the current one.</summary>
    /// <param name="current">The edition in force, or <see langword="null"/> if the school has published none.</param>
    /// <param name="text">The text of the agreement. Required.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The new edition, or the first validation failure encountered.</returns>
    public static Result<SignatureAgreement> Publish(SignatureAgreement? current, string? text, DateTime utcNow)
    {
        var textResult = Guard.RequiredText(
            text, MaxTextLength, DomainErrors.SignatureAgreement.TextEmpty, DomainErrors.SignatureAgreement.TextTooLong);
        if (textResult.IsFailure)
            return Result.Failure<SignatureAgreement>(textResult.Error);

        var edition = current is null ? FirstEdition : current.Edition + 1;

        return new SignatureAgreement(Guid.CreateVersion7(), edition, textResult.Value, utcNow);
    }
}
