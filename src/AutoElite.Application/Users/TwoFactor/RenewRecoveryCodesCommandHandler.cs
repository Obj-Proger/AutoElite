using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.TwoFactor;

/// <summary>Checks the code from the app and replaces the recovery codes.</summary>
internal sealed class RenewRecoveryCodesCommandHandler(
    IIdentityService identityService,
    ICurrentUser currentUser) : ICommandHandler<RenewRecoveryCodesCommand, RecoveryCodes>
{
    /// <inheritdoc />
    public async Task<Result<RecoveryCodes>> Handle(RenewRecoveryCodesCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.GetRequiredUserId();
        var state = await identityService.GetTwoFactorAsync(userId, cancellationToken);
        if (!state.Enabled)
            return Result.Failure<RecoveryCodes>(ApplicationErrors.Account.TwoFactorNotEnabled);

        if (!TwoFactorCodes.IsAppCode(command.Code!)
            || !await identityService.VerifyTwoFactorCodeAsync(userId, command.Code!, cancellationToken))
            return Result.Failure<RecoveryCodes>(ApplicationErrors.Account.CodeInvalid);

        return new RecoveryCodes(await identityService.RenewRecoveryCodesAsync(userId, cancellationToken));
    }
}
