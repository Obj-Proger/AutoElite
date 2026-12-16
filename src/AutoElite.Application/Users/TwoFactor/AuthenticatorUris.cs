namespace AutoElite.Application.Users.TwoFactor;

/// <summary>
/// Builds the <c>otpauth://totp</c> links that authenticator apps read from a QR code or open from a link: six digits
/// every thirty seconds with SHA-1, which every common app supports.
/// </summary>
public static class AuthenticatorUris
{
    /// <summary>Builds the link of a key.</summary>
    /// <param name="issuer">The name the app shows for the account, the name of the school.</param>
    /// <param name="accountName">The name of the account in the app, the email address of the user.</param>
    /// <param name="key">The secret key in Base32.</param>
    public static string Create(string issuer, string accountName, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(issuer);
        ArgumentException.ThrowIfNullOrWhiteSpace(accountName);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        // The issuer goes both before the account name and as a parameter, as the Key Uri Format recommends; a colon
        // inside it would split the label, so it is dropped there.
        var label = Uri.EscapeDataString(issuer.Replace(":", string.Empty, StringComparison.Ordinal)) + ":"
            + Uri.EscapeDataString(accountName);

        return $"otpauth://totp/{label}?secret={key}&issuer={Uri.EscapeDataString(issuer)}&algorithm=SHA1&digits=6&period=30";
    }
}
