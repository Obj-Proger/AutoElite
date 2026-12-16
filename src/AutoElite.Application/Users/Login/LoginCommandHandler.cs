using AutoElite.Application.Settings;
using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.Login;

/// <summary>
/// Checks the password first and only then the account state, so that only someone who knows the password learns that
/// the account is unconfirmed or deactivated. A user who signs in with a code gets a challenge instead of a session,
/// unless the device is one they marked; a user of whom the code is required but who has not connected an app uses up
/// one of the sign-ins the school leaves without it.
/// </summary>
internal sealed class LoginCommandHandler(
    IUserRepository userRepository,
    IIdentityService identityService,
    ISignInChallenges signInChallenges,
    ITrustedDevices trustedDevices,
    IUserRoleRepository userRoleRepository,
    SessionIssuer sessionIssuer,
    SchoolSettingsProvider settingsProvider,
    TimeProvider timeProvider) : ICommandHandler<LoginCommand, SignInOutcome>
{
    /// <inheritdoc />
    public async Task<Result<SignInOutcome>> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var emailResult = Email.Create(command.Email);
        var user = emailResult.IsSuccess
            ? await userRepository.GetByEmailAsync(emailResult.Value, cancellationToken)
            : null;

        if (user is null)
            return Result.Failure<SignInOutcome>(ApplicationErrors.Account.InvalidCredentials);

        var settings = await settingsProvider.GetAsync(cancellationToken);
        var check = await identityService.CheckPasswordAsync(user.Id, command.Password!, LockoutRules.From(settings), cancellationToken);
        switch (check)
        {
            case PasswordCheckResult.Succeeded:
                break;
            case PasswordCheckResult.LockedOut:
                var lockout = await identityService.GetLockoutAsync(user.Id, cancellationToken);

                return lockout.LockedUntilUtc is { } lockedUntilUtc
                    ? SignInOutcome.LockedOut(lockedUntilUtc)
                    : Result.Failure<SignInOutcome>(ApplicationErrors.Account.LockedOut);
            case PasswordCheckResult.EmailNotConfirmed:
                return Result.Failure<SignInOutcome>(ApplicationErrors.Account.EmailNotConfirmed);
            default:
                return Result.Failure<SignInOutcome>(ApplicationErrors.Account.InvalidCredentials);
        }

        if (!user.IsActive)
            return Result.Failure<SignInOutcome>(ApplicationErrors.Account.UserDeactivated);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var twoFactor = await identityService.GetTwoFactorAsync(user.Id, cancellationToken);
        if (twoFactor.Enabled)
        {
            if (!await trustedDevices.IsTrustedAsync(user.Id, command.TrustedDevice, utcNow, cancellationToken))
            {
                var challenge = await signInChallenges.CreateAsync(user.Id, utcNow, cancellationToken);

                return SignInOutcome.CodeRequired(challenge, (int)settings.TrustedDeviceLifetime.TotalDays);
            }
        }
        else if (settings.RequiresTwoFactor(await userRoleRepository.GetRolesAsync(user.Id, cancellationToken)))
        {
            await identityService.CountGraceSignInAsync(user.Id, cancellationToken);
        }

        await identityService.ClearFailedSignInsAsync(user.Id, cancellationToken);
        var tokens = await sessionIssuer.StartAsync(user, command.DeviceName, utcNow, cancellationToken);

        return SignInOutcome.SignedIn(tokens);
    }
}
