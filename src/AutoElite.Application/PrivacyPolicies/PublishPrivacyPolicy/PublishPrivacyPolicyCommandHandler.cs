namespace AutoElite.Application.PrivacyPolicies.PublishPrivacyPolicy;

/// <summary>Adds the next version after the current one.</summary>
internal sealed class PublishPrivacyPolicyCommandHandler(IPrivacyPolicyRepository policyRepository, TimeProvider timeProvider)
    : ICommandHandler<PublishPrivacyPolicyCommand, int>
{
    /// <inheritdoc />
    public async Task<Result<int>> Handle(PublishPrivacyPolicyCommand command, CancellationToken cancellationToken)
    {
        var current = await policyRepository.GetCurrentAsync(cancellationToken);

        var policyResult = PrivacyPolicy.Publish(current, command.Text, timeProvider.GetUtcNow().UtcDateTime);
        if (policyResult.IsFailure)
            return Result.Failure<int>(policyResult.Error);

        policyRepository.Add(policyResult.Value);

        return policyResult.Value.Version;
    }
}
