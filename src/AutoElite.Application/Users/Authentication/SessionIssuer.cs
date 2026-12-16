using AutoElite.Application.Settings;
using AutoElite.Application.Users.Sessions;

namespace AutoElite.Application.Users.Authentication;

/// <summary>
/// Issues the tokens of a new or renewed session. A refresh token lives as long as the school lets a session go unused,
/// and each renewal carries the session on, so it stays one entry in the list of the user's sessions. A user of whom the
/// school requires a code, and who has used up the sign-ins without one, gets an access token that only lets them connect
/// an authenticator app; the session renewed after that carries the full token.
/// </summary>
internal sealed class SessionIssuer(
    IUserRoleRepository userRoleRepository,
    IAccessTokenFactory accessTokenFactory,
    IRefreshTokenStore refreshTokenStore,
    IIdentityService identityService,
    SchoolSettingsProvider settingsProvider,
    IClientContext clientContext)
{
    /// <summary>Starts a new session on the device the request comes from.</summary>
    /// <param name="user">The user who signed in.</param>
    /// <param name="deviceName">
    /// The name the application gives its device, such as the model of the phone; without it the device is named after
    /// the User-Agent of the request.
    /// </param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public Task<AuthTokens> StartAsync(User user, string? deviceName, DateTime utcNow, CancellationToken cancellationToken)
    {
        var session = new RefreshTokenSession(
            user.Id,
            Guid.CreateVersion7(),
            utcNow,
            DeviceNames.Describe(deviceName, clientContext.UserAgent),
            clientContext.Address);

        return IssueAsync(user, session, utcNow, cancellationToken);
    }

    /// <summary>Renews a session whose refresh token was redeemed; the address is the one of this request.</summary>
    /// <param name="user">The user of the session.</param>
    /// <param name="session">The session of the redeemed token.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public Task<AuthTokens> RenewAsync(User user, RefreshTokenSession session, DateTime utcNow, CancellationToken cancellationToken) =>
        IssueAsync(user, session with { Address = clientContext.Address ?? session.Address }, utcNow, cancellationToken);

    private async Task<AuthTokens> IssueAsync(
        User user, RefreshTokenSession session, DateTime utcNow, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var roles = await userRoleRepository.GetRolesAsync(user.Id, cancellationToken);
        var mustSetUpTwoFactor = await MustSetUpTwoFactorAsync(user.Id, roles, settings, cancellationToken);
        var accessToken = accessTokenFactory.Create(user, roles, new AccessGrant(session.SessionId, mustSetUpTwoFactor), utcNow);
        var refreshToken = await refreshTokenStore.IssueAsync(session, utcNow, settings.SessionIdleLifetime, cancellationToken);

        return new AuthTokens(accessToken, refreshToken);
    }

    /// <summary>
    /// Determines whether the school requires a code of the user, who does not sign in with one and has no sign-ins
    /// without it left.
    /// </summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="roles">The roles of the user.</param>
    /// <param name="settings">The settings of the school.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    private async Task<bool> MustSetUpTwoFactorAsync(
        Guid userId, IReadOnlyCollection<UserRole> roles, SchoolSettings settings, CancellationToken cancellationToken)
    {
        if (!settings.RequiresTwoFactor(roles))
            return false;

        var state = await identityService.GetTwoFactorAsync(userId, cancellationToken);

        return !state.Enabled && state.GraceSignInsUsed > settings.TwoFactorGraceSignIns;
    }
}
