namespace AutoElite.Application.Users.AcceptInvitation;

/// <summary>
/// Sets the first password of an invited user. Following the emailed link proves that the address is the user's,
/// so the email is confirmed at the same time and the user can sign in. Once the school has published a privacy policy,
/// the user must also agree to the processing of their personal data under its current version, and the consent is
/// kept with the account.
/// </summary>
/// <param name="UserId">The identifier of the user, from the invitation link.</param>
/// <param name="Token">The invitation token, from the invitation link.</param>
/// <param name="Password">The new password; see <see cref="PasswordPolicy"/>.</param>
/// <param name="ConsentedPolicyVersion">
/// The version of the privacy policy the user agreed to, or <see langword="null"/> if they did not agree; ignored while the
/// school has published no policy.
/// </param>
[AllowAnonymousRequest]
public sealed record AcceptInvitationCommand(Guid UserId, string? Token, string? Password, int? ConsentedPolicyVersion) : ICommand;
