using AutoElite.Application.PrivacyPolicies;

namespace AutoElite.Application.Users.AcceptInvitation;

/// <summary>
/// Sets the password through the identity system. A wrong, expired or already used link, an unknown user and
/// a deactivated user all get the same error, so the link reveals nothing about accounts. The consent is checked first,
/// so that the link is not spent on a form that cannot be accepted.
/// </summary>
internal sealed class AcceptInvitationCommandHandler(
    IUserRepository userRepository,
    IIdentityService identityService,
    IPrivacyPolicyRepository policyRepository,
    TimeProvider timeProvider)
    : ICommandHandler<AcceptInvitationCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(AcceptInvitationCommand command, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is not { IsActive: true })
            return Result.Failure(ApplicationErrors.Account.InvitationInvalid);

        if (await identityService.IsActivatedAsync(user.Id, cancellationToken))
            return Result.Failure(ApplicationErrors.Account.AlreadyActivated);

        var consentResult = await PrivacyConsents.CheckIfPublishedAsync(
            policyRepository, command.ConsentedPolicyVersion, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        if (consentResult.IsFailure)
            return consentResult;

        var accepted = await identityService.AcceptInvitationAsync(user.Id, command.Token!, command.Password!, cancellationToken);
        if (!accepted)
            return Result.Failure(ApplicationErrors.Account.InvitationInvalid);

        if (consentResult.Value is { } consent)
            user.RecordConsent(consent);

        return Result.Success();
    }
}
