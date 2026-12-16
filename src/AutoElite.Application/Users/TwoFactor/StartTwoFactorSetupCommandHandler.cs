using AutoElite.Application.Settings;

namespace AutoElite.Application.Users.TwoFactor;

/// <summary>Creates the key and the link an authenticator app reads, named after the school.</summary>
internal sealed class StartTwoFactorSetupCommandHandler(
    IIdentityService identityService,
    IUserRepository userRepository,
    SchoolSettingsProvider settingsProvider,
    ICurrentUser currentUser) : ICommandHandler<StartTwoFactorSetupCommand, TwoFactorSetupKey>
{
    /// <inheritdoc />
    public async Task<Result<TwoFactorSetupKey>> Handle(StartTwoFactorSetupCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.GetRequiredUserId();
        var state = await identityService.GetTwoFactorAsync(userId, cancellationToken);
        if (state.Enabled)
            return Result.Failure<TwoFactorSetupKey>(ApplicationErrors.Account.TwoFactorAlreadyEnabled);

        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
            return Result.Failure<TwoFactorSetupKey>(ApplicationErrors.NotFound<User>());

        var settings = await settingsProvider.GetAsync(cancellationToken);
        var key = await identityService.StartTwoFactorSetupAsync(userId, cancellationToken);

        return new TwoFactorSetupKey(key, AuthenticatorUris.Create(settings.Name, user.Email.Value, key));
    }
}
