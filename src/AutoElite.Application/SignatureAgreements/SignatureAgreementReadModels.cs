namespace AutoElite.Application.SignatureAgreements;

/// <summary>The edition of the agreement in force, as a user reads it before accepting.</summary>
/// <param name="Edition">The number of the edition; the acceptance names it.</param>
/// <param name="Text">The text, in plain text with blank lines between paragraphs.</param>
/// <param name="PublishedAtUtc">When the edition was published.</param>
/// <param name="AcceptedAtUtc">When the user accepted this edition, in UTC, if they did.</param>
public sealed record MySignatureAgreement(int Edition, string Text, DateTime PublishedAtUtc, DateTime? AcceptedAtUtc);

/// <summary>An edition of the agreement, for the settings of the school.</summary>
/// <param name="Edition">The number of the edition.</param>
/// <param name="Text">The text.</param>
/// <param name="PublishedAtUtc">When the edition was published.</param>
/// <param name="AcceptedCount">How many users accepted it.</param>
public sealed record SignatureAgreementEdition(int Edition, string Text, DateTime PublishedAtUtc, int AcceptedCount);

/// <summary>The editions of the agreement, the latest, the one in force, first.</summary>
/// <param name="Editions">The editions.</param>
/// <param name="ActiveUsers">How many active users the school has, to set against those who accepted.</param>
public sealed record SignatureAgreementEditions(IReadOnlyList<SignatureAgreementEdition> Editions, int ActiveUsers);

/// <summary>Whether a user accepted the agreement, for the user card.</summary>
/// <param name="Edition">The edition the user accepted last.</param>
/// <param name="AcceptedAtUtc">When, in UTC.</param>
/// <param name="IsCurrent">Whether it is the edition in force; otherwise the user accepts the new one at the next sign-in.</param>
public sealed record SignatureAgreementStatus(int Edition, DateTime AcceptedAtUtc, bool IsCurrent);

/// <summary>Reads the editions of the agreement for the settings.</summary>
public interface ISignatureAgreementQueries
{
    /// <summary>Reads every edition with the number of users who accepted it.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<SignatureAgreementEditions> GetEditionsAsync(CancellationToken cancellationToken = default);
}
