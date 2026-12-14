namespace AutoElite.Application.PrivacyPolicies;

/// <summary>A published version of the privacy policy, as the website shows it.</summary>
/// <param name="Version">The number of the version; a consent refers to it.</param>
/// <param name="Text">The text, in plain text with blank lines between paragraphs.</param>
/// <param name="PublishedAtUtc">When the version was published.</param>
public sealed record PrivacyPolicyDetails(int Version, string Text, DateTime PublishedAtUtc)
{
    /// <summary>Copies the values of a version.</summary>
    /// <param name="policy">The version.</param>
    public static PrivacyPolicyDetails From(PrivacyPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);

        return new PrivacyPolicyDetails(policy.Version, policy.Text, policy.PublishedAtUtc);
    }
}
