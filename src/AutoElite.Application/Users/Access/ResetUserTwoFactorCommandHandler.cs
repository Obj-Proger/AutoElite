using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.Access;

/// <summary>Forgets the key, the recovery codes and the marked devices, and asks for the app at the next sign-in.</summary>
internal sealed class ResetUserTwoFactorCommandHandler(
    ManagedUsers managedUsers,
    IIdentityService identityService,
    ITrustedDevices trustedDevices,
    TimeProvider timeProvider) : ICommandHandler<ResetUserTwoFactorCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ResetUserTwoFactorCommand command, CancellationToken cancellationToken)
    {
        var managedResult = await managedUsers.LoadAsync(command.UserId, cancellationToken);
        if (managedResult.IsFailure)
            return managedResult;

        var state = await identityService.GetTwoFactorAsync(command.UserId, cancellationToken);
        if (!state.Enabled)
            return Result.Failure(ApplicationErrors.Account.TwoFactorNotEnabled);

        await identityService.DisableTwoFactorAsync(command.UserId, setUpAtNextSignIn: true, cancellationToken);
        await trustedDevices.ForgetAllAsync(command.UserId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

        return Result.Success();
    }
}
