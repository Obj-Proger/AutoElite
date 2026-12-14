namespace AutoElite.Domain.ValueObjects;

/// <summary>
/// The consent a person gave to the processing of their personal data (152-FZ): to which version of the school's
/// privacy policy, and when. It is kept with the record the person gave their data for, such as a lead from the
/// website or the account they set up from an invitation.
/// </summary>
public sealed class PersonalDataConsent : ValueObject
{
    /// <summary>Gets the version of the privacy policy the person agreed to.</summary>
    public int PolicyVersion { get; }

    /// <summary>Gets when the person agreed, in UTC.</summary>
    public DateTime GivenAtUtc { get; }

    private PersonalDataConsent(int policyVersion, DateTime givenAtUtc)
    {
        PolicyVersion = policyVersion;
        GivenAtUtc = givenAtUtc;
    }

    /// <summary>Validates and creates a consent.</summary>
    /// <param name="policyVersion">The version of the privacy policy, from 1.</param>
    /// <param name="givenAtUtc">When the person agreed, in UTC.</param>
    /// <returns>The consent, or a failure if the version is not a version of a policy.</returns>
    public static Result<PersonalDataConsent> Create(int policyVersion, DateTime givenAtUtc)
    {
        if (policyVersion < PrivacyPolicyVersions.First)
            return Result.Failure<PersonalDataConsent>(DomainErrors.PrivacyPolicy.VersionOutOfRange);

        return new PersonalDataConsent(policyVersion, givenAtUtc);
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return PolicyVersion;
        yield return GivenAtUtc;
    }
}

/// <summary>How the versions of the privacy policy are numbered.</summary>
public static class PrivacyPolicyVersions
{
    /// <summary>The version of the first policy a school publishes; each later one is one more.</summary>
    public const int First = 1;
}
