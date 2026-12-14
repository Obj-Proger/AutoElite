namespace AutoElite.Application.PrivacyPolicies.GetPrivacyPolicy;

/// <summary>Reads the current version, or fails if the school has published none yet.</summary>
internal sealed class GetPrivacyPolicyQueryHandler(IPrivacyPolicyRepository policyRepository)
    : IQueryHandler<GetPrivacyPolicyQuery, PrivacyPolicyDetails>
{
    /// <inheritdoc />
    public async Task<Result<PrivacyPolicyDetails>> Handle(GetPrivacyPolicyQuery query, CancellationToken cancellationToken)
    {
        var policy = await policyRepository.GetCurrentAsync(cancellationToken);

        return policy is null
            ? Result.Failure<PrivacyPolicyDetails>(ApplicationErrors.NotFound<PrivacyPolicy>())
            : PrivacyPolicyDetails.From(policy);
    }
}
