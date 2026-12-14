namespace AutoElite.Application.PrivacyPolicies;

/// <summary>
/// Checks the consent a person gives on a website form to the processing of their personal data: it must refer to the
/// version of the privacy policy that is current, so that the person has seen the text the school now follows.
/// </summary>
internal static class PrivacyConsents
{
    /// <summary>Checks a consent the form requires: it fails if the school has published no policy yet.</summary>
    /// <param name="policyRepository">The versions of the policy.</param>
    /// <param name="consentedVersion">The version the person agreed to, or <see langword="null"/> if they did not agree.</param>
    /// <param name="utcNow">The current time, recorded as the time of the consent.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The consent to record, or the reason it cannot be accepted.</returns>
    public static async Task<Result<PersonalDataConsent>> RequireAsync(
        IPrivacyPolicyRepository policyRepository, int? consentedVersion, DateTime utcNow, CancellationToken cancellationToken)
    {
        var policy = await policyRepository.GetCurrentAsync(cancellationToken);
        if (policy is null)
            return Result.Failure<PersonalDataConsent>(ApplicationErrors.PrivacyPolicy.NotPublished);

        return Check(policy, consentedVersion, utcNow);
    }

    /// <summary>
    /// Checks a consent the form asks for only once the school has published a policy: without one there is nothing to
    /// agree to, and the result holds <see langword="null"/>.
    /// </summary>
    /// <param name="policyRepository">The versions of the policy.</param>
    /// <param name="consentedVersion">The version the person agreed to, or <see langword="null"/> if they did not agree.</param>
    /// <param name="utcNow">The current time, recorded as the time of the consent.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The consent to record, if any, or the reason it cannot be accepted.</returns>
    public static async Task<Result<PersonalDataConsent?>> CheckIfPublishedAsync(
        IPrivacyPolicyRepository policyRepository, int? consentedVersion, DateTime utcNow, CancellationToken cancellationToken)
    {
        var policy = await policyRepository.GetCurrentAsync(cancellationToken);
        if (policy is null)
            return Result.Success<PersonalDataConsent?>(null);

        var consentResult = Check(policy, consentedVersion, utcNow);

        return consentResult.IsFailure
            ? Result.Failure<PersonalDataConsent?>(consentResult.Error)
            : Result.Success<PersonalDataConsent?>(consentResult.Value);
    }

    private static Result<PersonalDataConsent> Check(PrivacyPolicy policy, int? consentedVersion, DateTime utcNow)
    {
        if (consentedVersion is not { } version)
            return Result.Failure<PersonalDataConsent>(ApplicationErrors.PrivacyPolicy.ConsentRequired);

        return version == policy.Version
            ? PersonalDataConsent.Create(version, utcNow)
            : Result.Failure<PersonalDataConsent>(ApplicationErrors.PrivacyPolicy.ConsentOutdated);
    }
}
