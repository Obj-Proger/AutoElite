namespace AutoElite.Application.Users.TwoFactor;

/// <summary>The secret key of an authenticator app being connected.</summary>
/// <param name="Key">The key in Base32, as the app takes it when typed by hand; shown in groups of four.</param>
/// <param name="AuthenticatorUri">
/// The <c>otpauth://</c> link with the key, the name of the school and the email address of the user, for the QR code and
/// for opening the app on the same phone.
/// </param>
public sealed record TwoFactorSetupKey(string Key, string AuthenticatorUri);
