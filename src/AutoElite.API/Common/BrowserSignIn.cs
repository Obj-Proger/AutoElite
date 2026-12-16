using AutoElite.Application.Users.Authentication;

namespace AutoElite.API.Common;

/// <summary>
/// How a step of signing the website in ended. The refresh token of a started session and the token of a browser the
/// user marked are kept in HttpOnly cookies, so only the access token is in the answer.
/// </summary>
/// <param name="Status">How the step ended.</param>
/// <param name="AccessToken">The access token, when the user is signed in; the website keeps it in memory only.</param>
/// <param name="Challenge">The challenge to send with the code, when the code is required.</param>
/// <param name="LockedUntilUtc">Until when sign-in is closed, in UTC, when it is.</param>
/// <param name="TrustedDeviceDays">
/// For how many days a browser the user marks at the code step is spared the code, when a code is required; 0 when the
/// school does not let browsers be remembered.
/// </param>
public sealed record BrowserSignIn(
    SignInStatus Status,
    IssuedToken? AccessToken = null,
    IssuedToken? Challenge = null,
    DateTime? LockedUntilUtc = null,
    int? TrustedDeviceDays = null);
