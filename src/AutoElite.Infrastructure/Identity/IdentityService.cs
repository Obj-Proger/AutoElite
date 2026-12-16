using System.Security.Cryptography;
using System.Text;
using AutoElite.Application.Users;
using AutoElite.Application.Users.Authentication;
using Microsoft.AspNetCore.Identity;

namespace AutoElite.Infrastructure.Identity;

/// <summary>
/// Manages the sign-in accounts with ASP.NET Core Identity. Changes are tracked and saved by the unit of work of the
/// request, except for a failed sign-in, whose count must hold although the sign-in fails.
/// </summary>
/// <remarks>
/// Tokens sent by email depend on the security stamp of the account, which changes whenever the password or the email
/// address does, so accepting an invitation, resetting the password and changing the address each invalidate every
/// token sent before. Password rules are checked by the application first (<see cref="PasswordPolicy"/>); the identity
/// system is configured with the same limits, so its rejection of a password is a defect and is thrown. Failed sign-ins
/// are counted here rather than by the identity system, because the school sets how many close sign-in and for how
/// long, and wrong codes count together with wrong passwords.
/// </remarks>
internal sealed class IdentityService(
    UserManager<UserAccount> userManager,
    IUserStore<UserAccount> userStore,
    IUnitOfWork unitOfWork,
    IClientContext clientContext,
    TimeProvider timeProvider) : IIdentityService
{
    /// <summary>The purpose an invitation token is issued for.</summary>
    internal const string InvitationPurpose = "AcceptInvitation";

    /// <summary>How many recovery codes a user gets.</summary>
    internal const int RecoveryCodeCount = 10;

    // Recovery codes avoid letters and digits that look alike, so that a printed code is typed right.
    private const string RecoveryCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int RecoveryCodeHalfLength = 4;

    /// <inheritdoc />
    public async Task CreateAccountAsync(Guid userId, Email email, CancellationToken cancellationToken = default)
    {
        var account = new UserAccount { Id = userId, UserName = email.Value, Email = email.Value };

        EnsureSucceeded(await userManager.CreateAsync(account), "create the account");
    }

    /// <inheritdoc />
    public async Task<bool> IsActivatedAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await userManager.HasPasswordAsync(await AccountAsync(userId));

    /// <inheritdoc />
    public async Task<string> GenerateInvitationTokenAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await userManager.GenerateUserTokenAsync(
            await AccountAsync(userId), InvitationTokenProvider.ProviderName, InvitationPurpose);

    /// <inheritdoc />
    public async Task<bool> AcceptInvitationAsync(
        Guid userId, string token, string password, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);
        if (!await userManager.VerifyUserTokenAsync(account, InvitationTokenProvider.ProviderName, InvitationPurpose, token))
            return false;

        EnsureSucceeded(await userManager.AddPasswordAsync(account, password), "set the first password");
        account.EmailConfirmed = true;
        EnsureSucceeded(await userManager.UpdateAsync(account), "confirm the email address");

        return true;
    }

    /// <inheritdoc />
    public async Task<PasswordCheckResult> CheckPasswordAsync(
        Guid userId, string password, LockoutRules rules, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);
        if (IsLockedOut(account))
            return PasswordCheckResult.LockedOut;

        // A right password does not forget the failed sign-ins: a code may follow, and wrong codes count with them.
        if (await userManager.CheckPasswordAsync(account, password))
            return account.EmailConfirmed ? PasswordCheckResult.Succeeded : PasswordCheckResult.EmailNotConfirmed;

        // An account without a password cannot be signed in to, so wrong guesses at it are not counted.
        if (!await userManager.HasPasswordAsync(account))
            return PasswordCheckResult.WrongPassword;

        var lockedUntil = await CountFailureAsync(account, rules, cancellationToken);

        return lockedUntil is null ? PasswordCheckResult.WrongPassword : PasswordCheckResult.LockedOut;
    }

    /// <inheritdoc />
    public async Task<DateTime?> RecordFailedSignInAsync(
        Guid userId, LockoutRules rules, CancellationToken cancellationToken = default) =>
        await CountFailureAsync(await AccountAsync(userId), rules, cancellationToken);

    /// <inheritdoc />
    public async Task<SignInLockout> GetLockoutAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);

        return new SignInLockout(
            IsLockedOut(account) ? account.LockoutEnd!.Value.UtcDateTime : null,
            account.AccessFailedCount,
            account.LastFailedSignInAtUtc,
            account.LastFailedSignInAddress);
    }

    /// <inheritdoc />
    public async Task ClearFailedSignInsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);
        if (account.AccessFailedCount == 0)
            return;

        account.AccessFailedCount = 0;
        EnsureSucceeded(await userManager.UpdateAsync(account), "forget the failed sign-ins");
    }

    /// <inheritdoc />
    public async Task UnlockAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);
        account.LockoutEnd = null;
        account.AccessFailedCount = 0;
        EnsureSucceeded(await userManager.UpdateAsync(account), "open sign-in");
    }

    /// <inheritdoc />
    public async Task<string> GeneratePasswordResetTokenAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await userManager.GeneratePasswordResetTokenAsync(await AccountAsync(userId));

    /// <inheritdoc />
    /// <remarks>The link proves that the user reads the mail of the account, so a lockout ends as well.</remarks>
    public async Task<bool> ResetPasswordAsync(
        Guid userId, string token, string newPassword, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);
        if (IsInvalidToken(await userManager.ResetPasswordAsync(account, token, newPassword), "reset the password"))
            return false;

        account.EmailConfirmed = true;
        account.AccessFailedCount = 0;
        account.LockoutEnd = null;
        EnsureSucceeded(await userManager.UpdateAsync(account), "confirm the email address");

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> ChangePasswordAsync(
        Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        var result = await userManager.ChangePasswordAsync(await AccountAsync(userId), currentPassword, newPassword);
        if (result.Errors.Any(error => error.Code == userManager.ErrorDescriber.PasswordMismatch().Code))
            return false;

        EnsureSucceeded(result, "change the password");

        return true;
    }

    /// <inheritdoc />
    public async Task<string> GenerateEmailChangeTokenAsync(
        Guid userId, Email newEmail, CancellationToken cancellationToken = default) =>
        await userManager.GenerateChangeEmailTokenAsync(await AccountAsync(userId), newEmail.Value);

    /// <inheritdoc />
    public async Task<bool> ChangeEmailAsync(
        Guid userId, Email newEmail, string token, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);
        if (IsInvalidToken(await userManager.ChangeEmailAsync(account, newEmail.Value, token), "change the email address"))
            return false;

        EnsureSucceeded(await userManager.SetUserNameAsync(account, newEmail.Value), "change the sign-in name");

        return true;
    }

    /// <inheritdoc />
    public async Task<TwoFactorState> GetTwoFactorAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);
        var codesLeft = account.TwoFactorEnabled ? await RecoveryCodes.CountCodesAsync(account, cancellationToken) : 0;

        return new TwoFactorState(
            account.TwoFactorEnabled,
            account.TwoFactorEnabled ? account.TwoFactorEnabledAtUtc : null,
            codesLeft,
            account.TwoFactorGraceSignInsUsed);
    }

    /// <inheritdoc />
    public async Task<string> StartTwoFactorSetupAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);
        EnsureSucceeded(await userManager.ResetAuthenticatorKeyAsync(account), "create the authenticator key");

        return await userManager.GetAuthenticatorKeyAsync(account)
            ?? throw new InvalidOperationException($"The account {userId} has no authenticator key after creating one.");
    }

    /// <inheritdoc />
    public async Task<bool> VerifyTwoFactorCodeAsync(Guid userId, string code, CancellationToken cancellationToken = default)
    {
        var digits = new string([.. code.Where(char.IsAsciiDigit)]);
        if (digits.Length == 0)
            return false;

        return await userManager.VerifyTwoFactorTokenAsync(
            await AccountAsync(userId), userManager.Options.Tokens.AuthenticatorTokenProvider, digits);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> EnableTwoFactorAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);
        EnsureSucceeded(await userManager.SetTwoFactorEnabledAsync(account, true), "turn on the sign-in code");
        account.TwoFactorEnabledAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        account.TwoFactorGraceSignInsUsed = 0;

        return await ReplaceRecoveryCodesAsync(account, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> RenewRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await ReplaceRecoveryCodesAsync(await AccountAsync(userId), cancellationToken);

    /// <inheritdoc />
    public async Task<bool> RedeemRecoveryCodeAsync(Guid userId, string code, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);
        if (!await RecoveryCodes.RedeemCodeAsync(account, HashRecoveryCode(code), cancellationToken))
            return false;

        EnsureSucceeded(await userManager.UpdateAsync(account), "use up the recovery code");

        return true;
    }

    /// <inheritdoc />
    public async Task DisableTwoFactorAsync(Guid userId, bool setUpAtNextSignIn, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);
        EnsureSucceeded(await userManager.SetTwoFactorEnabledAsync(account, false), "turn off the sign-in code");

        // A new key that nobody has makes the codes of the old app useless.
        EnsureSucceeded(await userManager.ResetAuthenticatorKeyAsync(account), "forget the authenticator key");
        await RecoveryCodes.ReplaceCodesAsync(account, [], cancellationToken);
        account.TwoFactorEnabledAtUtc = null;
        if (setUpAtNextSignIn)
            account.TwoFactorGraceSignInsUsed = SchoolSettings.MaxTwoFactorGraceSignIns + 1;

        EnsureSucceeded(await userManager.UpdateAsync(account), "forget the recovery codes");
    }

    /// <inheritdoc />
    public async Task<int> CountGraceSignInAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = await AccountAsync(userId);

        // More than the most the school can leave is never needed, and the count cannot overflow.
        account.TwoFactorGraceSignInsUsed = Math.Min(account.TwoFactorGraceSignInsUsed + 1, SchoolSettings.MaxTwoFactorGraceSignIns + 1);
        EnsureSucceeded(await userManager.UpdateAsync(account), "count the sign-in without a code");

        return account.TwoFactorGraceSignInsUsed;
    }

    private IUserTwoFactorRecoveryCodeStore<UserAccount> RecoveryCodes => (IUserTwoFactorRecoveryCodeStore<UserAccount>)userStore;

    /// <summary>
    /// Issues new recovery codes for the account. Only their hashes are stored, so that a copy of the database does not
    /// let anyone past the code; the codes themselves are shown to the user once.
    /// </summary>
    private async Task<IReadOnlyList<string>> ReplaceRecoveryCodesAsync(UserAccount account, CancellationToken cancellationToken)
    {
        var codes = Enumerable.Range(0, RecoveryCodeCount).Select(_ => NewRecoveryCode()).ToList();
        await RecoveryCodes.ReplaceCodesAsync(account, codes.Select(HashRecoveryCode), cancellationToken);
        EnsureSucceeded(await userManager.UpdateAsync(account), "store the recovery codes");

        return codes;
    }

    private static string NewRecoveryCode() =>
        string.Concat(
            RandomNumberGenerator.GetString(RecoveryCodeAlphabet, RecoveryCodeHalfLength),
            "-",
            RandomNumberGenerator.GetString(RecoveryCodeAlphabet, RecoveryCodeHalfLength));

    // The code as typed: case, spaces and dashes do not matter.
    private static string HashRecoveryCode(string code)
    {
        var normalized = new string([.. code.Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant)]);

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
    }

    private bool IsLockedOut(UserAccount account) => account.LockoutEnd > timeProvider.GetUtcNow();

    /// <summary>
    /// Counts a failure on the account and closes sign-in once the count reaches the limit; saved at once, so that the
    /// count holds although the request fails.
    /// </summary>
    /// <returns>Until when sign-in is closed, in UTC, if this failure closed it.</returns>
    private async Task<DateTime?> CountFailureAsync(UserAccount account, LockoutRules rules, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var now = timeProvider.GetUtcNow();
        account.AccessFailedCount++;
        account.LastFailedSignInAtUtc = now.UtcDateTime;
        account.LastFailedSignInAddress = clientContext.Address is { Length: <= UserAccount.MaxAddressLength } address ? address : null;

        DateTime? lockedUntil = null;
        if (account.AccessFailedCount >= rules.MaxFailedSignIns)
        {
            account.LockoutEnd = now + rules.Duration;
            account.AccessFailedCount = 0;
            lockedUntil = account.LockoutEnd.Value.UtcDateTime;
        }

        EnsureSucceeded(await userManager.UpdateAsync(account), "count the failed sign-in");
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return lockedUntil;
    }

    private async Task<UserAccount> AccountAsync(Guid userId) =>
        await userManager.FindByIdAsync(userId.ToString())
        ?? throw new InvalidOperationException($"The user {userId} has no sign-in account.");

    /// <summary>Tells whether the operation failed only because the token was wrong or expired.</summary>
    private bool IsInvalidToken(IdentityResult result, string operation)
    {
        if (result.Errors.Any(error => error.Code == userManager.ErrorDescriber.InvalidToken().Code))
            return true;

        EnsureSucceeded(result, operation);

        return false;
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not {operation}: {string.Join("; ", result.Errors.Select(error => $"{error.Code}: {error.Description}"))}");
        }
    }
}
