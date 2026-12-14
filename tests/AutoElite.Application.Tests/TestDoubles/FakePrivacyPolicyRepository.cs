using AutoElite.Application.PrivacyPolicies;
using AutoElite.Domain.Entities;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakePrivacyPolicyRepository : IPrivacyPolicyRepository
{
    public List<PrivacyPolicy> Policies { get; } = [];

    /// <summary>Publishes the next version with a sample text, as an administrator would.</summary>
    public PrivacyPolicy Publish(string text = "Policy text")
    {
        var policy = PrivacyPolicy.Publish(Policies.LastOrDefault(), text, TestData.Now).Value;
        Policies.Add(policy);

        return policy;
    }

    public Task<PrivacyPolicy?> GetCurrentAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Policies.MaxBy(policy => policy.Version));

    public void Add(PrivacyPolicy policy) => Policies.Add(policy);
}
