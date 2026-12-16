using System.Security.Claims;

namespace AutoElite.Web.Authentication;

/// <summary>
/// Where the site takes a user who has just signed in: to setting up the sign-in code when the school requires it and
/// they may not go on without it, to the agreement on the electronic signature when there is one to accept, else to
/// the page they asked for.
/// </summary>
public static class AfterSignIn
{
    /// <summary>The page of setting up the sign-in code.</summary>
    public const string TwoFactorPage = "account/two-factor";

    /// <summary>The page of the agreement on the simple electronic signature.</summary>
    public const string AgreementPage = "agreement";

    /// <summary>Gives the page to open next.</summary>
    /// <param name="user">The signed-in user.</param>
    /// <param name="returnUrl">The page of the site the user asked for, starting with a slash.</param>
    /// <returns>The address of the page to open.</returns>
    public static string Next(ClaimsPrincipal user, string returnUrl)
    {
        ArgumentNullException.ThrowIfNull(user);
        var back = Uri.EscapeDataString(returnUrl);
        if (user.HasClaim(claim => claim.Type == WebClaims.TwoFactorSetup))
            return $"{TwoFactorPage}?returnUrl={back}";

        return user.HasClaim(claim => claim.Type == WebClaims.SignatureAgreement)
            ? $"{AgreementPage}?returnUrl={back}"
            : returnUrl;
    }

    /// <summary>
    /// Keeps a page of this site only, so that a link to a page of signing in cannot send the user to another site.
    /// </summary>
    /// <param name="returnUrl">The page from the address, if any.</param>
    /// <returns>The page, or the start page when it is missing or leads elsewhere.</returns>
    public static string SafeReturnUrl(string? returnUrl) =>
        returnUrl is { Length: > 1 } url && url[0] == '/' && url[1] is not '/' and not '\\' ? url : "/start";
}
