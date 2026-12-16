using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Client.Authentication;

/// <summary>
/// The session of the website. Its refresh token stays in an HttpOnly cookie that the API sets and no script of the
/// page can read; the access token is kept in memory only, so that it is gone with the page. When the page opens, the
/// session is restored from the cookie, if the browser has one; the access token is renewed with the cookie when it
/// expires or the API rejects it. One renewal runs at a time, across the tabs of the browser too
/// (<see cref="ISessionRenewalLock"/>). When the API refuses to renew, the session has ended: <see cref="Changed"/>
/// tells the website to ask the user to sign in again.
/// </summary>
/// <param name="createAuthenticationApi">
/// Creates the client of the API whose requests carry the header of the website (<see cref="WebsiteHeaderHandler"/>)
/// and the cookies of the browser.
/// </param>
/// <param name="timeProvider">The clock.</param>
/// <param name="renewalLock">Keeps the tabs of the browser from renewing at the same moment, if there is one.</param>
public sealed class BrowserSession(
    Func<AutoEliteApiClient> createAuthenticationApi,
    TimeProvider timeProvider,
    ISessionRenewalLock? renewalLock = null) : IAccessTokens, IDisposable
{
    // An access token this close to its expiry is renewed before a request, so that it does not expire on the way.
    private static readonly TimeSpan _renewalMargin = TimeSpan.FromMinutes(1);

    private readonly SemaphoreSlim _renewal = new(1, 1);
    private volatile Access? _access;

    // Whether the session was restored from the cookie, or signed in or out since the page opened.
    private bool _isRestored;

    /// <summary>Occurs when the user signs in or out, or when the session ends because the API refused to renew it.</summary>
    public event EventHandler? Changed;

    /// <summary>Gets a value indicating whether the user is signed in on this page.</summary>
    public bool IsSignedIn => _access is not null;

    /// <summary>
    /// Restores the session from the cookie of the browser, once after the page opens; later calls give the state the
    /// session is in.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns><see langword="true"/> when the user is signed in.</returns>
    /// <exception cref="HttpRequestException">The API could not be reached; the session can be restored later.</exception>
    public async Task<bool> RestoreAsync(CancellationToken cancellationToken)
    {
        await _renewal.WaitAsync(cancellationToken);
        try
        {
            if (!_isRestored)
                await RefreshAsync(cancellationToken);

            return _access is not null;
        }
        finally
        {
            _renewal.Release();
        }
    }

    /// <summary>
    /// Signs in with the email address and the password; the API keeps the refresh token in its cookie. The code from the
    /// authenticator app may have to follow (<see cref="CompleteSignInAsync"/>), unless the browser was remembered, which
    /// the API reads from a cookie of its own.
    /// </summary>
    /// <param name="email">The email address.</param>
    /// <param name="password">The password.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Where the sign-in stands.</returns>
    /// <exception cref="ApiException">The API refused the sign-in; its status tells why.</exception>
    public Task<SignInStep> SignInAsync(string email, string password, CancellationToken cancellationToken) =>
        SignInWithAsync(
            api => api.Api.V1.Auth.Browser.Login.PostAsync(
                new LoginCommand { Email = email, Password = password }, cancellationToken: cancellationToken),
            cancellationToken);

    /// <summary>Completes a sign-in with the code from the authenticator app or a recovery code.</summary>
    /// <param name="challenge">The challenge of the step that asked for the code.</param>
    /// <param name="code">The six digits of the app or a recovery code.</param>
    /// <param name="rememberDevice">Whether this browser is spared the code at the next sign-ins.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Where the sign-in stands: signed in, or closed after too many wrong codes.</returns>
    /// <exception cref="ApiException">The API refused the code or the challenge; its problem tells which.</exception>
    public Task<SignInStep> CompleteSignInAsync(string challenge, string code, bool rememberDevice, CancellationToken cancellationToken) =>
        SignInWithAsync(
            api => api.Api.V1.Auth.Browser.Login.Code.PostAsync(
                new CompleteSignInCommand { Challenge = challenge, Code = code, RememberDevice = rememberDevice },
                cancellationToken: cancellationToken),
            cancellationToken);

    /// <summary>
    /// Signs out: the API ends the session and removes its cookie, and the access token is forgotten. When the API
    /// cannot be reached, the user stays signed in, since the cookie would restore the session on the next visit.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <exception cref="HttpRequestException">The API could not be reached; the user is still signed in.</exception>
    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        await _renewal.WaitAsync(cancellationToken);
        try
        {
            try
            {
                await createAuthenticationApi().Api.V1.Auth.Browser.Logout.PostAsync(cancellationToken: cancellationToken);
            }
            catch (ApiException)
            {
                // The session has already ended on the API.
            }

            _access = null;
            _isRestored = true;
        }
        finally
        {
            _renewal.Release();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        if (!_isRestored)
            await RestoreAsync(cancellationToken);

        if (_access is not { } access)
            return null;

        return access.ExpiresAt - _renewalMargin > timeProvider.GetUtcNow()
            ? access.Token
            : await RenewAsync(access.Token, cancellationToken);
    }

    /// <summary>
    /// Renews the session now, so that the next requests carry what changed in the meantime: a token that only let the
    /// user set up the sign-in code becomes a full one once the code is set up.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The new access token, or <see langword="null"/> when nobody is signed in or the session has ended.</returns>
    public async Task<string?> RenewNowAsync(CancellationToken cancellationToken) =>
        _access is { } access ? await RenewAsync(access.Token, cancellationToken) : null;

    /// <summary>
    /// Changes the password of the signed-in user. All sessions end, on every device, and this page goes on in a new one,
    /// whose refresh token the API keeps in its cookie.
    /// </summary>
    /// <param name="currentPassword">The current password.</param>
    /// <param name="newPassword">The new password.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <exception cref="InvalidOperationException">Nobody is signed in.</exception>
    /// <exception cref="ApiException">The API refused the change; its problem tells why.</exception>
    public async Task ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        var accessToken = await GetAccessTokenAsync(cancellationToken)
            ?? throw new InvalidOperationException("Nobody is signed in to change the password.");

        await _renewal.WaitAsync(cancellationToken);
        try
        {
            var answer = await createAuthenticationApi().Api.V1.Auth.Browser.Password.PostAsync(
                new ChangePasswordCommand { CurrentPassword = currentPassword, NewPassword = newPassword },
                request => request.Headers.Add("Authorization", $"Bearer {accessToken}"),
                cancellationToken);
            _access = AccessOf(answer?.AccessToken);
        }
        finally
        {
            _renewal.Release();
        }
    }

    /// <inheritdoc />
    public async Task<string?> RenewAsync(string staleAccessToken, CancellationToken cancellationToken)
    {
        await _renewal.WaitAsync(cancellationToken);
        try
        {
            if (_access is not { } access)
                return null;

            if (access.Token != staleAccessToken)
                return access.Token;

            await RefreshAsync(cancellationToken);

            return _access?.Token;
        }
        finally
        {
            _renewal.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _renewal.Dispose();

    // Sends a step of the sign-in and keeps the access token when the session has started.
    private async Task<SignInStep> SignInWithAsync(Func<AutoEliteApiClient, Task<BrowserSignIn?>> send, CancellationToken cancellationToken)
    {
        await _renewal.WaitAsync(cancellationToken);
        try
        {
            var answer = await send(createAuthenticationApi());
            if (answer?.Status != SignInStatus.SignedIn)
                return SignInStep.Of(answer?.Status, answer?.Challenge, answer?.LockedUntilUtc, answer?.TrustedDeviceDays);

            _access = AccessOf(answer.AccessToken);
            _isRestored = true;
        }
        finally
        {
            _renewal.Release();
        }

        Changed?.Invoke(this, EventArgs.Empty);

        return SignInStep.SignedIn;
    }

    // Renews the access token with the cookie; the caller holds the renewal. Without a network nothing changes.
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var wasSignedIn = _access is not null;
        BrowserAccess? renewed = null;
        var hasEnded = false;
        async Task Refresh()
        {
            try
            {
                renewed = await createAuthenticationApi().Api.V1.Auth.Browser.Refresh.PostAsync(cancellationToken: cancellationToken);
            }
            catch (ApiException exception) when (exception.ResponseStatusCode is 400 or 401)
            {
                hasEnded = true;
            }
        }

        if (renewalLock is null)
            await Refresh();
        else
            await renewalLock.RunAsync(Refresh, cancellationToken);

        _isRestored = true;
        if (!hasEnded)
        {
            _access = AccessOf(renewed?.AccessToken);

            return;
        }

        _access = null;
        if (wasSignedIn)
            Changed?.Invoke(this, EventArgs.Empty);
    }

    private static Access AccessOf(IssuedToken? accessToken) =>
        accessToken is { Value: { } token, ExpiresAtUtc: { } expiresAt }
            ? new Access(token, expiresAt)
            : throw new InvalidOperationException("The API answered without the access token of the session.");

    // The access token of the session and when it expires.
    private sealed record Access(string Token, DateTimeOffset ExpiresAt);
}
