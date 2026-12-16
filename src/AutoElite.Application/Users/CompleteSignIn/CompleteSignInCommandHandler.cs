using AutoElite.Application.Settings;
using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.CompleteSignIn;

/// <summary>
/// Checks the code of an open challenge. Six digits are taken for a code from the app, anything else for a recovery
/// code, which is used up. A wrong code is counted; once sign-in closes, the challenge closes with it.
/// </summary>
internal sealed class CompleteSignInCommandHandler(
    IUserRepository userRepository,
    IIdentityService identityService,
    ISignInChallenges signInChallenges,
    ITrustedDevices trustedDevices,
    SessionIssuer sessionIssuer,
    SchoolSettingsProvider settingsProvider,
    TimeProvider timeProvider) : ICommandHandler<CompleteSignInCommand, SignInOutcome>
{
    /// <inheritdoc />
    public async Task<Result<SignInOutcome>> Handle(CompleteSignInCommand command, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var userId = await signInChallenges.FindUserAsync(command.Challenge!, utcNow, cancellationToken);
        var user = userId is { } id ? await userRepository.GetByIdAsync(id, cancellationToken) : null;
        if (user is null)
            return Result.Failure<SignInOutcome>(ApplicationErrors.Account.SignInChallengeInvalid);

        if (!user.IsActive)
        {
            await signInChallenges.CloseAsync(command.Challenge!, utcNow, cancellationToken);

            return Result.Failure<SignInOutcome>(ApplicationErrors.Account.UserDeactivated);
        }

        var lockout = await identityService.GetLockoutAsync(user.Id, cancellationToken);
        if (lockout.LockedUntilUtc is { } lockedUntilUtc)
            return await CloseAsLockedOutAsync(command.Challenge!, lockedUntilUtc, utcNow, cancellationToken);

        var settings = await settingsProvider.GetAsync(cancellationToken);
        if (!await IsRightCodeAsync(user.Id, command.Code!, cancellationToken))
        {
            var lockedUntil = await identityService.RecordFailedSignInAsync(user.Id, LockoutRules.From(settings), cancellationToken);

            return lockedUntil is { } until
                ? await CloseAsLockedOutAsync(command.Challenge!, until, utcNow, cancellationToken)
                : Result.Failure<SignInOutcome>(ApplicationErrors.Account.CodeInvalid);
        }

        await signInChallenges.CloseAsync(command.Challenge!, utcNow, cancellationToken);
        await identityService.ClearFailedSignInsAsync(user.Id, cancellationToken);

        IssuedToken? trustedDevice = null;
        if (command.RememberDevice && settings.TrustedDeviceLifetime > TimeSpan.Zero)
        {
            trustedDevice = await trustedDevices.TrustAsync(
                user.Id, command.DeviceName, utcNow, settings.TrustedDeviceLifetime, cancellationToken);
        }

        var tokens = await sessionIssuer.StartAsync(user, command.DeviceName, utcNow, cancellationToken);

        return SignInOutcome.SignedIn(tokens, trustedDevice);
    }

    /// <summary>Checks a code from the app, or uses up a recovery code.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="code">The code the user entered.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    private async Task<bool> IsRightCodeAsync(Guid userId, string code, CancellationToken cancellationToken) =>
        TwoFactorCodes.IsAppCode(code)
            ? await identityService.VerifyTwoFactorCodeAsync(userId, code, cancellationToken)
            : await identityService.RedeemRecoveryCodeAsync(userId, code, cancellationToken);

    /// <summary>Closes the challenge of a user whose sign-in is closed, and tells the client until when.</summary>
    /// <param name="challenge">The challenge.</param>
    /// <param name="lockedUntilUtc">Until when sign-in is closed, in UTC.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    private async Task<Result<SignInOutcome>> CloseAsLockedOutAsync(
        string challenge, DateTime lockedUntilUtc, DateTime utcNow, CancellationToken cancellationToken)
    {
        await signInChallenges.CloseAsync(challenge, utcNow, cancellationToken);

        return SignInOutcome.LockedOut(lockedUntilUtc);
    }
}
