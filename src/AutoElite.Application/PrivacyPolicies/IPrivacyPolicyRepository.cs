namespace AutoElite.Application.PrivacyPolicies;

/// <summary>Loads and adds the published versions of the privacy policy; a published version is never changed.</summary>
public interface IPrivacyPolicyRepository
{
    /// <summary>Loads the current version, the one with the highest number.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The current version, or <see langword="null"/> if the school has published none yet.</returns>
    Task<PrivacyPolicy?> GetCurrentAsync(CancellationToken cancellationToken = default);

    /// <summary>Starts tracking a new version; it is inserted on the next save.</summary>
    /// <param name="policy">The new version.</param>
    void Add(PrivacyPolicy policy);
}
