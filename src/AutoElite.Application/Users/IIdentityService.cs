using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users;

/// <summary>
/// The sign-in account of a user: password, email confirmation and the tokens sent by email. The infrastructure
/// implements it with ASP.NET Core Identity; the account shares its identifier with the <see cref="User"/>.
/// </summary>
/// <remarks>Changes to accounts are tracked like aggregate changes and saved by <see cref="IUnitOfWork"/>.</remarks>
public interface IIdentityService
{
    /// <summary>
    /// Creates the account of a new user, without a password and with an unconfirmed email address, so that the user
    /// cannot sign in until the invitation is accepted.
    /// </summary>
    /// <param name="userId">The identifier of the new user.</param>
    /// <param name="email">The user's email address, which is also the sign-in name.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task CreateAccountAsync(Guid userId, Email email, CancellationToken cancellationToken = default);

    /// <summary>Determines whether the user has accepted the invitation and set a password.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<bool> IsActivatedAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Generates a single-purpose, time-limited token that lets the user set the first password.</summary>
    /// <param name="userId">The identifier of a user who has not accepted the invitation yet.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<string> GenerateInvitationTokenAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks the invitation token and, if it is valid, sets the first password and confirms the email address.
    /// Accepting invalidates every invitation token of the user.
    /// </summary>
    /// <param name="userId">The identifier of a user who has not accepted the invitation yet.</param>
    /// <param name="token">The token from the invitation link.</param>
    /// <param name="password">A password that follows <see cref="PasswordPolicy"/>.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns><see langword="false"/> if the token is wrong or expired; nothing is changed then.</returns>
    Task<bool> AcceptInvitationAsync(Guid userId, string token, string password, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks the password at sign-in. Wrong passwords are counted as <see cref="RecordFailedSignInAsync"/> does, and too
    /// many in a row lock the account for a while; a right one leaves the count to <see cref="ClearFailedSignInsAsync"/>,
    /// since a wrong code may still follow.
    /// </summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="password">The password entered by the user.</param>
    /// <param name="rules">When sign-in closes and for how long, as the school set it.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<PasswordCheckResult> CheckPasswordAsync(
        Guid userId, string password, LockoutRules rules, CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts a wrong password or code, with its time and the address of the client; once the count reaches the limit,
    /// sign-in closes for the time the rules give and the count starts again. The implementation saves this at once,
    /// so it holds even though the sign-in fails.
    /// </summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="rules">When sign-in closes and for how long, as the school set it.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Until when sign-in is closed, in UTC, if this failure closed it.</returns>
    Task<DateTime?> RecordFailedSignInAsync(Guid userId, LockoutRules rules, CancellationToken cancellationToken = default);

    /// <summary>Reads the failed sign-ins of the account and whether sign-in is closed now.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<SignInLockout> GetLockoutAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Forgets the wrong passwords and codes counted so far, once the user has signed in.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task ClearFailedSignInsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Opens sign-in to the account before its time and forgets the failed sign-ins.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task UnlockAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Generates a single-purpose, time-limited token that lets the user set a new password.</summary>
    /// <param name="userId">The identifier of a user who has set a password.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<string> GeneratePasswordResetTokenAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks the reset token and, if it is valid, replaces the password. The link was emailed to the user, so the
    /// email address is confirmed as well. Resetting invalidates every reset token of the user.
    /// </summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="token">The token from the reset link.</param>
    /// <param name="newPassword">A password that follows <see cref="PasswordPolicy"/>.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns><see langword="false"/> if the token is wrong or expired; nothing is changed then.</returns>
    Task<bool> ResetPasswordAsync(Guid userId, string token, string newPassword, CancellationToken cancellationToken = default);

    /// <summary>Replaces the password of a signed-in user who knows the current one.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="currentPassword">The current password.</param>
    /// <param name="newPassword">A password that follows <see cref="PasswordPolicy"/>.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns><see langword="false"/> if the current password is wrong; nothing is changed then.</returns>
    Task<bool> ChangePasswordAsync(
        Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a single-purpose, time-limited token bound to the new address, which proves that the user can read
    /// mail sent there.
    /// </summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="newEmail">The address the user wants to use.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<string> GenerateEmailChangeTokenAsync(Guid userId, Email newEmail, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks the token and, if it is valid for the address, makes the address the confirmed sign-in name of the
    /// account. Changing invalidates every token of the user sent by email.
    /// </summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="newEmail">The address from the confirmation link.</param>
    /// <param name="token">The token from the confirmation link.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns><see langword="false"/> if the token is wrong, expired or for another address; nothing is changed then.</returns>
    Task<bool> ChangeEmailAsync(Guid userId, Email newEmail, string token, CancellationToken cancellationToken = default);

    /// <summary>Reads whether the user signs in with a code from an authenticator app.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<TwoFactorState> GetTwoFactorAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts connecting an authenticator app: creates a new secret key for it, which replaces the key of an earlier
    /// attempt, so that only the key shown last can be confirmed. Sign-in does not ask for a code until
    /// <see cref="EnableTwoFactorAsync"/>.
    /// </summary>
    /// <param name="userId">The identifier of a user who does not sign in with a code yet.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The secret key in Base32, for the QR code and for typing by hand.</returns>
    Task<string> StartTwoFactorSetupAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Checks a six-digit code from the authenticator app against the key of the user.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="code">The code the user entered; spaces are ignored.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<bool> VerifyTwoFactorCodeAsync(Guid userId, string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes sign-in ask for a code from the app whose key the user confirmed, and issues new recovery codes in place of
    /// any earlier ones.
    /// </summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The recovery codes, shown to the user once and stored only as hashes.</returns>
    Task<IReadOnlyList<string>> EnableTwoFactorAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Issues new recovery codes; the earlier ones stop working.</summary>
    /// <param name="userId">The identifier of a user who signs in with a code.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The recovery codes, shown to the user once.</returns>
    Task<IReadOnlyList<string>> RenewRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Uses up a recovery code in place of a code from the app.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="code">The recovery code the user entered; case and dashes are ignored.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns><see langword="false"/> if the code is not one of the user's unused codes.</returns>
    Task<bool> RedeemRecoveryCodeAsync(Guid userId, string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops asking the user for a code: forgets the key of the app and the recovery codes.
    /// </summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="setUpAtNextSignIn">
    /// Whether the user must connect an app again at the next sign-in, without the sign-ins the school leaves, as after
    /// the administrator reset the code of a lost phone.
    /// </param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task DisableTwoFactorAsync(Guid userId, bool setUpAtNextSignIn, CancellationToken cancellationToken = default);

    /// <summary>Counts a sign-in without a code while the code is required of the user.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>How many such sign-ins the user has made, this one included.</returns>
    Task<int> CountGraceSignInAsync(Guid userId, CancellationToken cancellationToken = default);
}
