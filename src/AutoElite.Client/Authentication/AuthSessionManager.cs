using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Client.Authentication;

/// <summary>
/// The session of the signed-in user: signs in and out, and gives the access token of each request, renewing the
/// session with its refresh token when the access token expires or the API rejects it. One renewal runs at a time and
/// requests that wait for it take its result, since the API ends every session of a user whose refresh token is
/// presented twice. When the API refuses the refresh token, the session is forgotten and <see cref="SessionEnded"/>
/// tells the application to ask the user to sign in again. Without a network the session is kept.
/// </summary>
/// <param name="createAuthenticationApi">Creates the client of the API whose requests carry no access token.</param>
/// <param name="store">Where the session is kept.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="trustedDevices">
/// Keeps the tokens that spare this device the sign-in code; without it the code is asked at every sign-in.
/// </param>
/// <param name="deviceName">Gives the name of the device the sessions are listed under, such as «Pixel 8», if known.</param>
public sealed class AuthSessionManager(
    Func<AutoEliteApiClient> createAuthenticationApi,
    IAuthSessionStore store,
    TimeProvider timeProvider,
    ITrustedDeviceStore? trustedDevices = null,
    Func<string?>? deviceName = null) : IAccessTokens, IDisposable
{
    // An access token this close to its expiry is renewed before a request, so that it does not expire on the way.
    private static readonly TimeSpan _renewalMargin = TimeSpan.FromMinutes(1);

    private readonly SemaphoreSlim _renewal = new(1, 1);

    /// <summary>Occurs when the API refuses to renew the session, which is then forgotten.</summary>
    public event EventHandler? SessionEnded;

    /// <summary>Tells whether a session is kept whose refresh token has not expired.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns><see langword="true"/> when the user is signed in.</returns>
    public async Task<bool> IsSignedInAsync(CancellationToken cancellationToken) =>
        await store.GetAsync(cancellationToken) is { } session && session.RefreshTokenExpiresAt > timeProvider.GetUtcNow();

    /// <summary>
    /// Signs in with the email address and the password and keeps the new session, unless the code from the
    /// authenticator app must follow (<see cref="CompleteSignInAsync"/>) or sign-in is closed. A device the user asked to
    /// be remembered on is spared the code.
    /// </summary>
    /// <param name="email">The email address.</param>
    /// <param name="password">The password.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Where the sign-in stands.</returns>
    /// <exception cref="ApiException">The API refused the sign-in; its problem tells why.</exception>
    public async Task<SignInStep> SignInAsync(string email, string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);

        var trustedDevice = trustedDevices is null ? null : await trustedDevices.GetAsync(email, cancellationToken);
        var outcome = await createAuthenticationApi().Api.V1.Auth.Login.PostAsync(
            new LoginCommand { Email = email, Password = password, DeviceName = deviceName?.Invoke(), TrustedDevice = trustedDevice },
            cancellationToken: cancellationToken);

        return await KeepAsync(email, outcome, cancellationToken);
    }

    /// <summary>Completes a sign-in with the code from the authenticator app or a recovery code.</summary>
    /// <param name="email">The email address the sign-in started with.</param>
    /// <param name="challenge">The challenge of the step that asked for the code.</param>
    /// <param name="code">The six digits of the app or a recovery code.</param>
    /// <param name="rememberDevice">Whether this device is spared the code at the next sign-ins.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Where the sign-in stands: signed in, or closed after too many wrong codes.</returns>
    /// <exception cref="ApiException">
    /// The API refused the code (Account.CodeInvalid; the challenge stays usable) or the challenge
    /// (Account.SignInChallengeInvalid; the sign-in starts again).
    /// </exception>
    public async Task<SignInStep> CompleteSignInAsync(
        string email, string challenge, string code, bool rememberDevice, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);

        var outcome = await createAuthenticationApi().Api.V1.Auth.Login.Code.PostAsync(
            new CompleteSignInCommand
            {
                Challenge = challenge,
                Code = code,
                RememberDevice = rememberDevice && trustedDevices is not null,
                DeviceName = deviceName?.Invoke()
            },
            cancellationToken: cancellationToken);

        return await KeepAsync(email, outcome, cancellationToken);
    }

    /// <summary>
    /// Changes the password of the signed-in user. The API ends every session of the user and starts a new one for this
    /// device, which is kept in place of the old one, so that the user stays signed in here and only here.
    /// </summary>
    /// <param name="currentPassword">The current password.</param>
    /// <param name="newPassword">The new password.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <exception cref="ApiException">The API refused the change; its problem tells why.</exception>
    /// <exception cref="InvalidOperationException">Nobody is signed in.</exception>
    public async Task ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        var accessToken = await GetAccessTokenAsync(cancellationToken)
            ?? throw new InvalidOperationException("Nobody is signed in.");

        // The client of the session sends no access token of its own, so the request carries the one read above.
        var tokens = await createAuthenticationApi().Api.V1.Me.Password.PostAsync(
            new ChangePasswordCommand { CurrentPassword = currentPassword, NewPassword = newPassword },
            request => request.Headers.Add("Authorization", $"Bearer {accessToken}"),
            cancellationToken);

        await _renewal.WaitAsync(cancellationToken);
        try
        {
            await store.SaveAsync(SessionOf(tokens), cancellationToken);
        }
        finally
        {
            _renewal.Release();
        }
    }

    /// <summary>
    /// Signs out: forgets the session and ends it on the API; without a network it ends there when it expires.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        await _renewal.WaitAsync(cancellationToken);
        try
        {
            if (await store.GetAsync(cancellationToken) is not { } session)
                return;

            await store.ClearAsync(cancellationToken);
            try
            {
                await createAuthenticationApi().Api.V1.Auth.Logout.PostAsync(
                    new LogoutCommand { RefreshToken = session.RefreshToken }, cancellationToken: cancellationToken);
            }
            catch (Exception exception) when (exception is ApiException or HttpRequestException)
            {
                // The user is signed out here; the session on the API expires with its refresh token.
            }
        }
        finally
        {
            _renewal.Release();
        }
    }

    /// <summary>Gives the access token for a request, renewed first when it is about to expire.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The access token, or <see langword="null"/> when nobody is signed in.</returns>
    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        if (await store.GetAsync(cancellationToken) is not { } session)
            return null;

        return session.AccessTokenExpiresAt - _renewalMargin > timeProvider.GetUtcNow()
            ? session.AccessToken
            : await RenewAsync(session.AccessToken, cancellationToken);
    }

    /// <summary>
    /// Renews the session now, so that the next requests carry what changed in the meantime: a token that only let the
    /// user set up the sign-in code becomes a full one once the code is set up.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The new access token, or <see langword="null"/> when nobody is signed in or the session has ended.</returns>
    public async Task<string?> RenewNowAsync(CancellationToken cancellationToken) =>
        await store.GetAsync(cancellationToken) is { } session ? await RenewAsync(session.AccessToken, cancellationToken) : null;

    /// <summary>
    /// Renews the session whose access token expired or was rejected, unless another request has already renewed it.
    /// </summary>
    /// <param name="staleAccessToken">The access token that expired or was rejected.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The new access token, or <see langword="null"/> when the session has ended.</returns>
    public async Task<string?> RenewAsync(string staleAccessToken, CancellationToken cancellationToken)
    {
        await _renewal.WaitAsync(cancellationToken);
        try
        {
            if (await store.GetAsync(cancellationToken) is not { } session)
                return null;

            if (session.AccessToken != staleAccessToken)
                return session.AccessToken;

            AuthTokens? tokens;
            try
            {
                tokens = await createAuthenticationApi().Api.V1.Auth.Refresh.PostAsync(
                    new RefreshTokensCommand { RefreshToken = session.RefreshToken }, cancellationToken: cancellationToken);
            }
            catch (ApiException exception) when (exception.ResponseStatusCode is 400 or 401)
            {
                await store.ClearAsync(cancellationToken);
                SessionEnded?.Invoke(this, EventArgs.Empty);

                return null;
            }

            var renewed = SessionOf(tokens);
            await store.SaveAsync(renewed, cancellationToken);

            return renewed.AccessToken;
        }
        finally
        {
            _renewal.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _renewal.Dispose();

    /// <summary>Keeps the session and the token of the device a sign-in answered with, if it started a session.</summary>
    private async Task<SignInStep> KeepAsync(string email, SignInOutcome? outcome, CancellationToken cancellationToken)
    {
        if (outcome?.Status != SignInStatus.SignedIn)
            return SignInStep.Of(outcome?.Status, outcome?.Challenge, outcome?.LockedUntilUtc, outcome?.TrustedDeviceDays);

        await store.SaveAsync(SessionOf(outcome.Tokens), cancellationToken);
        if (trustedDevices is not null && outcome.TrustedDevice is { Value: { } device, ExpiresAtUtc: { } expiresAt })
            await trustedDevices.SaveAsync(email, device, expiresAt, cancellationToken);

        return SignInStep.SignedIn;
    }

    private static AuthSession SessionOf(AuthTokens? tokens) =>
        tokens is
        {
            AccessToken: { Value: { } accessToken, ExpiresAtUtc: { } accessTokenExpiresAt },
            RefreshToken: { Value: { } refreshToken, ExpiresAtUtc: { } refreshTokenExpiresAt }
        }
            ? new AuthSession(accessToken, accessTokenExpiresAt, refreshToken, refreshTokenExpiresAt)
            : throw new InvalidOperationException("The API answered without the tokens of the session.");
}
