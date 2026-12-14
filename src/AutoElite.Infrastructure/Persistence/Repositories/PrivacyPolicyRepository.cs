using AutoElite.Application.PrivacyPolicies;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads and adds the published versions of the privacy policy.</summary>
internal sealed class PrivacyPolicyRepository(AutoEliteDbContext dbContext) : IPrivacyPolicyRepository
{
    /// <inheritdoc />
    public Task<PrivacyPolicy?> GetCurrentAsync(CancellationToken cancellationToken = default) =>
        dbContext.Set<PrivacyPolicy>().OrderByDescending(policy => policy.Version).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(PrivacyPolicy policy) => dbContext.Set<PrivacyPolicy>().Add(policy);
}
