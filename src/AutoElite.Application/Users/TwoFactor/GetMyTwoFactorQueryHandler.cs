using AutoElite.Application.Settings;

namespace AutoElite.Application.Users.TwoFactor;

/// <summary>Combines the state of the account with the requirements the school set for the user's roles.</summary>
internal sealed class GetMyTwoFactorQueryHandler(
    IIdentityService identityService,
    IUserRoleRepository userRoleRepository,
    SchoolSettingsProvider settingsProvider,
    ICurrentUser currentUser) : IQueryHandler<GetMyTwoFactorQuery, TwoFactorStatus>
{
    /// <inheritdoc />
    public async Task<Result<TwoFactorStatus>> Handle(GetMyTwoFactorQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.GetRequiredUserId();
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var state = await identityService.GetTwoFactorAsync(userId, cancellationToken);
        var required = settings.RequiresTwoFactor(await userRoleRepository.GetRolesAsync(userId, cancellationToken));
        var graceLeft = required && !state.Enabled
            ? Math.Max(0, settings.TwoFactorGraceSignIns - state.GraceSignInsUsed)
            : 0;

        return new TwoFactorStatus(
            state.Enabled,
            state.EnabledAtUtc,
            state.RecoveryCodesLeft,
            required,
            graceLeft,
            currentUser.MustSetUpTwoFactor,
            (int)settings.TrustedDeviceLifetime.TotalDays);
    }
}
