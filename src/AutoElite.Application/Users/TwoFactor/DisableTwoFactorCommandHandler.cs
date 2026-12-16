using AutoElite.Application.Settings;
using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.TwoFactor;

/// <summary>Checks the requirement of the school and the code, then forgets the key, the recovery codes and the devices.</summary>
internal sealed class DisableTwoFactorCommandHandler(
    IIdentityService identityService,
    ITrustedDevices trustedDevices,
    IUserRoleRepository userRoleRepository,
    SchoolSettingsProvider settingsProvider,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<DisableTwoFactorCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DisableTwoFactorCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.GetRequiredUserId();
        var state = await identityService.GetTwoFactorAsync(userId, cancellationToken);
        if (!state.Enabled)
            return Result.Failure(ApplicationErrors.Account.TwoFactorNotEnabled);

        var settings = await settingsProvider.GetAsync(cancellationToken);
        if (settings.RequiresTwoFactor(await userRoleRepository.GetRolesAsync(userId, cancellationToken)))
            return Result.Failure(ApplicationErrors.Account.TwoFactorRequired);

        if (!TwoFactorCodes.IsAppCode(command.Code!)
            || !await identityService.VerifyTwoFactorCodeAsync(userId, command.Code!, cancellationToken))
            return Result.Failure(ApplicationErrors.Account.CodeInvalid);

        await identityService.DisableTwoFactorAsync(userId, setUpAtNextSignIn: false, cancellationToken);
        await trustedDevices.ForgetAllAsync(userId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

        return Result.Success();
    }
}
