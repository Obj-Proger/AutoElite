using Microsoft.AspNetCore.Identity;

namespace AutoElite.Infrastructure.Identity;

/// <summary>
/// The sign-in account of a <see cref="User"/>: the password hash, email confirmation, lockout and the security stamp
/// that the tokens sent by email depend on. It shares its identifier with the user; the user is the source of truth
/// for everything else, and the account keeps a copy of the email address as its sign-in name.
/// </summary>
/// <remarks>Public only because the database context derives from the identity context of this type.</remarks>
public sealed class UserAccount : IdentityUser<Guid>
{
    /// <summary>The longest IP address: an IPv6 address with an IPv4 tail.</summary>
    public const int MaxAddressLength = 45;

    /// <summary>Gets or sets when the last wrong password or code was entered, in UTC, if ever.</summary>
    public DateTime? LastFailedSignInAtUtc { get; set; }

    /// <summary>Gets or sets the IP address the last wrong password or code came from, if known.</summary>
    public string? LastFailedSignInAddress { get; set; }

    /// <summary>Gets or sets when the user connected an authenticator app, in UTC, while sign-in asks for its code.</summary>
    public DateTime? TwoFactorEnabledAtUtc { get; set; }

    /// <summary>
    /// Gets or sets how many times the user signed in without a code while the code was required of them; reset when the
    /// user connects the app.
    /// </summary>
    public int TwoFactorGraceSignInsUsed { get; set; }
}
