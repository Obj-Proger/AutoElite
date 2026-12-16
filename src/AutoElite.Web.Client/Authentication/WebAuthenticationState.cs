using System.Globalization;
using System.Security.Claims;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Authentication;

/// <summary>
/// Tells the components who is signed in: the user of the <see cref="BrowserSession"/>, with their name, email
/// address, roles, permissions, photo and branch from their profile, which the API gives, and whether they must set up the
/// sign-in code or have an agreement to accept; nobody when the session cannot be restored or the API cannot be reached.
/// The state is read again whenever the session changes, and on <see cref="RefreshAsync"/>.
/// </summary>
internal sealed class WebAuthenticationState : AuthenticationStateProvider, IDisposable
{
    /// <summary>The type of the authentication of the signed-in user.</summary>
    public const string AuthenticationType = "AutoElite";

    private static readonly AuthenticationState _anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

    private readonly BrowserSession _session;
    private readonly Func<AutoEliteApiClient> _createApi;
    private readonly IJSRuntime _js;
    private Task<AuthenticationState>? _state;

    /// <summary>Initializes a new instance of the <see cref="WebAuthenticationState"/> class.</summary>
    /// <param name="session">The session of the website.</param>
    /// <param name="createApi">Creates the client of the API.</param>
    /// <param name="js">Calls the scripts of the page.</param>
    public WebAuthenticationState(BrowserSession session, Func<AutoEliteApiClient> createApi, IJSRuntime js)
    {
        _session = session;
        _createApi = createApi;
        _js = js;
        _session.Changed += OnSessionChanged;
    }

    /// <inheritdoc />
    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= ReadAsync();

    /// <inheritdoc />
    public void Dispose() => _session.Changed -= OnSessionChanged;

    /// <summary>
    /// Reads the signed-in user again, for what changed without a new sign-in: the code set up, the agreement accepted.
    /// </summary>
    /// <returns>The state as read anew.</returns>
    public Task<AuthenticationState> RefreshAsync()
    {
        _state = ReadAsync();
        NotifyAuthenticationStateChanged(_state);

        return _state;
    }

    private void OnSessionChanged(object? sender, EventArgs e)
    {
        _state = ReadAsync();
        NotifyAuthenticationStateChanged(_state);
    }

    // The name of the user as the site shows it, first name first.
    private static string NameOf(string? firstName, string? lastName) =>
        string.Join(' ', new[] { firstName, lastName }.Where(part => !string.IsNullOrWhiteSpace(part)));

    // Reads who is signed in and leaves the mark of it for the public pages, which the host renders without the session.
    private async Task<AuthenticationState> ReadAsync()
    {
        var state = await ReadUserAsync();
        await _js.InvokeVoidAsync("autoEliteSite.setSignedIn", state.User.Identity?.IsAuthenticated == true);

        return state;
    }

    private async Task<AuthenticationState> ReadUserAsync()
    {
        try
        {
            if (!await _session.RestoreAsync(CancellationToken.None))
                return _anonymous;

            var profile = await _createApi().Api.V1.Me.GetAsync();
            if (profile is not { Id: { } id, Email: { } email })
                return _anonymous;

            List<Claim> claims =
            [
                new(ClaimTypes.NameIdentifier, id.ToString("D", CultureInfo.InvariantCulture)),
                new(ClaimTypes.Name, NameOf(profile.FirstName, profile.LastName)),
                new(ClaimTypes.Email, email)
            ];
            claims.AddRange((profile.Roles ?? []).OfType<UserRole>().Select(role => new Claim(ClaimTypes.Role, role.ToString())));
            if (profile.PhotoDocumentId is { } photo)
                claims.Add(new Claim(WebClaims.PhotoDocumentId, photo.ToString("D", CultureInfo.InvariantCulture)));
            claims.AddRange((profile.Permissions ?? []).OfType<Permission>()
                .Select(permission => new Claim(WebClaims.Permission, permission.ToString())));
            if (!string.IsNullOrWhiteSpace(profile.BranchName))
                claims.Add(new Claim(WebClaims.BranchName, profile.BranchName));
            if (profile.MustSetUpTwoFactor == true)
                claims.Add(new Claim(WebClaims.TwoFactorSetup, bool.TrueString));
            if (profile.SignatureAgreementToAccept is { } edition)
                claims.Add(new Claim(WebClaims.SignatureAgreement, edition.ToString(CultureInfo.InvariantCulture)));

            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, AuthenticationType)));
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException)
        {
            // Without the API nobody is signed in; the state is read again when the session changes.
            _state = null;

            return _anonymous;
        }
    }
}
