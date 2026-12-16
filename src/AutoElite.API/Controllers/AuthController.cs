using AutoElite.API.Common;
using AutoElite.API.Hosting;
using AutoElite.Application.Common;
using AutoElite.Application.Users.AcceptInvitation;
using AutoElite.Application.Users.Authentication;
using AutoElite.Application.Users.ChangePassword;
using AutoElite.Application.Users.CompleteSignIn;
using AutoElite.Application.Users.ConfirmEmailChange;
using AutoElite.Application.Users.Login;
using AutoElite.Application.Users.Logout;
using AutoElite.Application.Users.RefreshTokens;
using AutoElite.Application.Users.RequestPasswordReset;
using AutoElite.Application.Users.ResetPassword;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AutoElite.API.Controllers;

/// <summary>
/// Signing in and out, renewing a session, and the links the system emails: accepting an invitation, resetting a
/// password and confirming a new email address (FR-1.1..1.4). Every request here works without a signed-in user.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/auth")]
public sealed class AuthController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>
    /// Signs in with the email address and the password: starts a session, or, for a user who signs in with a code,
    /// answers the challenge to send with it to <see cref="CompleteLogin"/>. Too many wrong passwords and codes in a
    /// row close sign-in for a while, and the answer says until when.
    /// </summary>
    /// <param name="command">The email address, the password, the name of the device and the token of a marked device.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>How sign-in went on: the tokens of the session, the challenge, or the time sign-in opens again.</returns>
    [HttpPost("login")]
    [EnableRateLimiting(ApiRateLimiting.SensitivePolicy)]
    [ProducesResponseType<SignInOutcome>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Login(LoginCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Completes signing in with the code from the authenticator app or a recovery code. When the user asks not to be
    /// asked on this device again, the answer carries the token the device sends at later sign-ins.
    /// </summary>
    /// <param name="command">The challenge, the code and whether to remember the device.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The tokens of the session, or the time sign-in opens again.</returns>
    [HttpPost("login/code")]
    [EnableRateLimiting(ApiRateLimiting.SensitivePolicy)]
    [ProducesResponseType<SignInOutcome>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CompleteLogin(CompleteSignInCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Renews a session: exchanges its refresh token, which is then used up, for new tokens. A refresh token presented
    /// a second time ends all sessions of its user, since it may have been stolen.
    /// </summary>
    /// <param name="command">The refresh token.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The new tokens of the session.</returns>
    [HttpPost("refresh")]
    [ProducesResponseType<AuthTokens>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(RefreshTokensCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Ends a session; an unknown or expired refresh token is ignored, so signing out always succeeds.</summary>
    /// <param name="command">The refresh token of the session.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(LogoutCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Signs the website in as <see cref="Login"/> does, but keeps the refresh token of a started session in an HttpOnly
    /// cookie and answers the access token only, which the website keeps in memory. The token of a browser the user
    /// marked as their own is read from its cookie.
    /// </summary>
    /// <param name="command">The email address and the password.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>How sign-in went on: the access token, the challenge, or the time sign-in opens again.</returns>
    [HttpPost("browser/login")]
    [EnableRateLimiting(ApiRateLimiting.SensitivePolicy)]
    [ProducesResponseType<BrowserSignIn>(StatusCodes.Status200OK)]
    public async Task<IActionResult> BrowserLogin(LoginCommand command, CancellationToken cancellationToken)
    {
        if (!BrowserSessionCookie.IsFromWebsite(Request))
            return Failure(ApplicationErrors.Auth.Forbidden);

        var fromWebsite = command with { DeviceName = null, TrustedDevice = BrowserSessionCookie.ReadTrustedDevice(Request) };

        return RespondToWebsite(await dispatcher.Send(fromWebsite, cancellationToken));
    }

    /// <summary>
    /// Completes signing the website in with a code, as <see cref="CompleteLogin"/> does; a browser the user marks as
    /// their own keeps its token in an HttpOnly cookie.
    /// </summary>
    /// <param name="command">The challenge, the code and whether to remember the browser.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The access token, or the time sign-in opens again.</returns>
    [HttpPost("browser/login/code")]
    [EnableRateLimiting(ApiRateLimiting.SensitivePolicy)]
    [ProducesResponseType<BrowserSignIn>(StatusCodes.Status200OK)]
    public async Task<IActionResult> BrowserCompleteLogin(CompleteSignInCommand command, CancellationToken cancellationToken)
    {
        if (!BrowserSessionCookie.IsFromWebsite(Request))
            return Failure(ApplicationErrors.Auth.Forbidden);

        return RespondToWebsite(await dispatcher.Send(command with { DeviceName = null }, cancellationToken));
    }

    /// <summary>
    /// Renews the session of the website with the refresh token of its cookie, which is then used up and replaced;
    /// the website calls it when it starts, to stay signed in, and when its access token expires. A session that cannot
    /// be renewed loses its cookie.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The new access token of the session.</returns>
    [HttpPost("browser/refresh")]
    [ProducesResponseType<BrowserAccess>(StatusCodes.Status200OK)]
    public async Task<IActionResult> BrowserRefresh(CancellationToken cancellationToken)
    {
        if (!BrowserSessionCookie.IsFromWebsite(Request))
            return Failure(ApplicationErrors.Auth.Forbidden);

        if (BrowserSessionCookie.Read(Request) is not { } refreshToken)
            return Failure(ApplicationErrors.Auth.Unauthenticated);

        var result = await dispatcher.Send(new RefreshTokensCommand(refreshToken), cancellationToken);
        if (!result.IsSuccess)
            BrowserSessionCookie.Delete(Response);

        return RespondToWebsite(result);
    }

    /// <summary>
    /// Changes the password of the user signed in on the website, as <c>me/password</c> does: all sessions end, and the
    /// website goes on in a new one, whose refresh token replaces the old one in the cookie.
    /// </summary>
    /// <param name="command">The current and the new password.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The access token of the new session.</returns>
    [HttpPost("browser/password")]
    [EnableRateLimiting(ApiRateLimiting.SensitivePolicy)]
    [ProducesResponseType<BrowserAccess>(StatusCodes.Status200OK)]
    public async Task<IActionResult> BrowserChangePassword(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        if (!BrowserSessionCookie.IsFromWebsite(Request))
            return Failure(ApplicationErrors.Auth.Forbidden);

        return RespondToWebsite(await dispatcher.Send(command, cancellationToken));
    }

    /// <summary>Ends the session of the website and removes its cookie; it always succeeds.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("browser/logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> BrowserLogout(CancellationToken cancellationToken)
    {
        if (!BrowserSessionCookie.IsFromWebsite(Request))
            return Failure(ApplicationErrors.Auth.Forbidden);

        if (BrowserSessionCookie.Read(Request) is { } refreshToken)
        {
            var result = await dispatcher.Send(new LogoutCommand(refreshToken), cancellationToken);
            if (!result.IsSuccess)
                return Failure(result.Error);
        }

        BrowserSessionCookie.Delete(Response);

        return NoContent();
    }

    /// <summary>Accepts an invitation from its emailed link: sets the first password and confirms the email address.</summary>
    /// <param name="command">The user and the token from the link, and the password.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("invitation")]
    [EnableRateLimiting(ApiRateLimiting.SensitivePolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> AcceptInvitation(AcceptInvitationCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Emails a link to set a new password. It always succeeds, so that it tells nobody which addresses have accounts.
    /// </summary>
    /// <param name="command">The email address of the account.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("password/forgot")]
    [EnableRateLimiting(ApiRateLimiting.SensitivePolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RequestPasswordReset(RequestPasswordResetCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Sets a new password from the emailed link and ends all sessions of the user.</summary>
    /// <param name="command">The user and the token from the link, and the new password.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("password/reset")]
    [EnableRateLimiting(ApiRateLimiting.SensitivePolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(ResetPasswordCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Confirms a new email address from the emailed link; it becomes the sign-in name.</summary>
    /// <param name="command">The user, the new address and the token from the link.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("email/confirm")]
    [EnableRateLimiting(ApiRateLimiting.SensitivePolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> ConfirmEmailChange(ConfirmEmailChangeCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    // Keeps the tokens of a step of signing in in the cookies and answers the access token only.
    private IActionResult RespondToWebsite(Result<SignInOutcome> result)
    {
        if (!result.IsSuccess)
            return Failure(result.Error);

        var outcome = result.Value;
        if (outcome.TrustedDevice is { } trustedDevice)
            BrowserSessionCookie.WriteTrustedDevice(Response, trustedDevice);

        if (outcome.Tokens is { } tokens)
            BrowserSessionCookie.Write(Response, tokens.RefreshToken);

        return Ok(new BrowserSignIn(
            outcome.Status, outcome.Tokens?.AccessToken, outcome.Challenge, outcome.LockedUntilUtc, outcome.TrustedDeviceDays));
    }

    // Keeps the refresh token of a renewed session in the cookie and answers the access token only.
    private IActionResult RespondToWebsite(Result<AuthTokens> result)
    {
        if (!result.IsSuccess)
            return Failure(result.Error);

        BrowserSessionCookie.Write(Response, result.Value.RefreshToken);

        return Ok(new BrowserAccess(result.Value.AccessToken));
    }
}
