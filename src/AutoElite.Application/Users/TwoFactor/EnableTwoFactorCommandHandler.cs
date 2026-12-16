namespace AutoElite.Application.Users.TwoFactor;

/// <summary>Checks the code against the key being connected and turns the code on with new recovery codes.</summary>
internal sealed class EnableTwoFactorCommandHandler(
    IIdentityService identityService,
    ICurrentUser currentUser) : ICommandHandler<EnableTwoFactorCommand, RecoveryCodes>
{
    /// <inheritdoc />
    public async Task<Result<RecoveryCodes>> Handle(EnableTwoFactorCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.GetRequiredUserId();
        var state = await identityService.GetTwoFactorAsync(userId, cancellationToken);
        if (state.Enabled)
            return Result.Failure<RecoveryCodes>(ApplicationErrors.Account.TwoFactorAlreadyEnabled);

        if (!await identityService.VerifyTwoFactorCodeAsync(userId, command.Code!, cancellationToken))
            return Result.Failure<RecoveryCodes>(ApplicationErrors.Account.CodeInvalid);

        return new RecoveryCodes(await identityService.EnableTwoFactorAsync(userId, cancellationToken));
    }
}
