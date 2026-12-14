using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A published version of the school's policy on the processing of personal data (152-FZ). A version is never changed:
/// publishing a new text adds the next version, so that every consent keeps pointing at the text the person read.
/// </summary>
public sealed class PrivacyPolicy : AuditableEntity
{
    /// <summary>The longest text of a policy.</summary>
    public const int MaxTextLength = 50_000;

    /// <summary>Gets the number of the version, from <see cref="PrivacyPolicyVersions.First"/>.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the text of the policy, plain text with paragraphs separated by blank lines.</summary>
    public string Text { get; private set; } = null!;

    /// <summary>Gets when the version was published, in UTC.</summary>
    public DateTime PublishedAtUtc { get; private set; }

    private PrivacyPolicy(Guid id, int version, string text, DateTime publishedAtUtc) : base(id)
    {
        Version = version;
        Text = text;
        PublishedAtUtc = publishedAtUtc;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private PrivacyPolicy()
    {
    }

    /// <summary>Publishes the first version of the policy, or the version after the current one.</summary>
    /// <param name="current">The version in force, or <see langword="null"/> if the school has published none.</param>
    /// <param name="text">The text of the policy. Required.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The new version, or the first validation failure encountered.</returns>
    public static Result<PrivacyPolicy> Publish(PrivacyPolicy? current, string? text, DateTime utcNow)
    {
        var textResult = Guard.RequiredText(text, MaxTextLength, DomainErrors.PrivacyPolicy.TextEmpty, DomainErrors.PrivacyPolicy.TextTooLong);
        if (textResult.IsFailure)
            return Result.Failure<PrivacyPolicy>(textResult.Error);

        var version = current is null ? PrivacyPolicyVersions.First : current.Version + 1;

        return new PrivacyPolicy(Guid.CreateVersion7(), version, textResult.Value, utcNow);
    }
}
