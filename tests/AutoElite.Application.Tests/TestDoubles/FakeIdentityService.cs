using AutoElite.Application.Users;
using AutoElite.Application.Users.Authentication;
using AutoElite.Domain.Entities;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeIdentityService : IIdentityService
{
    /// <summary>The code the authenticator app of every fake account shows.</summary>
    public const string AppCode = "123456";

    // The time of the fake records of the account, the time of the tests.
    private static readonly DateTime Now = TestData.Now;

    private readonly Dictionary<Guid, Account> _accounts = [];
    private int _tokenCount;

    public IReadOnlyDictionary<Guid, Account> Accounts => _accounts;

    public Task CreateAccountAsync(Guid userId, Email email, CancellationToken cancellationToken = default)
    {
        _accounts.Add(userId, new Account(email));

        return Task.CompletedTask;
    }

    public Task<bool> IsActivatedAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_accounts.TryGetValue(userId, out var account) && account.Password is not null);

    public Task<string> GenerateInvitationTokenAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var token = $"invitation-{++_tokenCount}";
        _accounts[userId].InvitationTokens.Add(token);

        return Task.FromResult(token);
    }

    public Task<bool> AcceptInvitationAsync(Guid userId, string token, string password, CancellationToken cancellationToken = default)
    {
        var account = _accounts[userId];
        if (!account.InvitationTokens.Contains(token))
            return Task.FromResult(false);

        account.Password = password;
        account.EmailConfirmed = true;
        account.InvitationTokens.Clear();

        return Task.FromResult(true);
    }

    public Task<PasswordCheckResult> CheckPasswordAsync(
        Guid userId, string password, LockoutRules rules, CancellationToken cancellationToken = default)
    {
        var account = _accounts[userId];
        if (account.IsLockedOut)
            return Task.FromResult(PasswordCheckResult.LockedOut);

        if (account.Password is null || account.Password != password)
        {
            var lockedOut = account.Password is not null && Count(account, rules) is not null;

            return Task.FromResult(lockedOut ? PasswordCheckResult.LockedOut : PasswordCheckResult.WrongPassword);
        }

        return Task.FromResult(account.EmailConfirmed ? PasswordCheckResult.Succeeded : PasswordCheckResult.EmailNotConfirmed);
    }

    public Task<DateTime?> RecordFailedSignInAsync(Guid userId, LockoutRules rules, CancellationToken cancellationToken = default) =>
        Task.FromResult(Count(_accounts[userId], rules));

    public Task<SignInLockout> GetLockoutAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = _accounts[userId];

        return Task.FromResult(new SignInLockout(
            account.IsLockedOut ? account.LockedUntilUtc ?? Now.AddMinutes(15) : null, account.FailedSignIns, null, null));
    }

    public Task ClearFailedSignInsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        _accounts[userId].FailedSignIns = 0;

        return Task.CompletedTask;
    }

    public Task UnlockAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = _accounts[userId];
        account.IsLockedOut = false;
        account.LockedUntilUtc = null;
        account.FailedSignIns = 0;

        return Task.CompletedTask;
    }

    public Task<string> GeneratePasswordResetTokenAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var token = $"reset-{++_tokenCount}";
        _accounts[userId].ResetTokens.Add(token);

        return Task.FromResult(token);
    }

    public Task<bool> ResetPasswordAsync(Guid userId, string token, string newPassword, CancellationToken cancellationToken = default)
    {
        var account = _accounts[userId];
        if (!account.ResetTokens.Contains(token))
            return Task.FromResult(false);

        account.Password = newPassword;
        account.EmailConfirmed = true;
        account.ResetTokens.Clear();

        return Task.FromResult(true);
    }

    public Task<bool> ChangePasswordAsync(
        Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        var account = _accounts[userId];
        if (account.Password != currentPassword)
            return Task.FromResult(false);

        account.Password = newPassword;

        return Task.FromResult(true);
    }

    public Task<string> GenerateEmailChangeTokenAsync(Guid userId, Email newEmail, CancellationToken cancellationToken = default)
    {
        var token = $"email-{++_tokenCount}";
        _accounts[userId].EmailChangeTokens.Add((token, newEmail));

        return Task.FromResult(token);
    }

    public Task<bool> ChangeEmailAsync(Guid userId, Email newEmail, string token, CancellationToken cancellationToken = default)
    {
        var account = _accounts[userId];
        if (!account.EmailChangeTokens.Contains((token, newEmail)))
            return Task.FromResult(false);

        account.Email = newEmail;
        account.EmailConfirmed = true;
        account.EmailChangeTokens.Clear();

        return Task.FromResult(true);
    }

    public Task<TwoFactorState> GetTwoFactorAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (!_accounts.TryGetValue(userId, out var account))
            return Task.FromResult(new TwoFactorState(false, null, 0, 0));

        return Task.FromResult(new TwoFactorState(
            account.TwoFactorEnabled, account.TwoFactorEnabled ? Now : null, account.RecoveryCodes.Count, account.GraceSignInsUsed));
    }

    public Task<string> StartTwoFactorSetupAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        _accounts[userId].AuthenticatorKey = $"KEY{++_tokenCount}";

        return Task.FromResult(_accounts[userId].AuthenticatorKey!);
    }

    public Task<bool> VerifyTwoFactorCodeAsync(Guid userId, string code, CancellationToken cancellationToken = default) =>
        Task.FromResult(_accounts[userId].AuthenticatorKey is not null && code.Replace(" ", string.Empty, StringComparison.Ordinal) == AppCode);

    public Task<IReadOnlyList<string>> EnableTwoFactorAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = _accounts[userId];
        account.TwoFactorEnabled = true;
        account.GraceSignInsUsed = 0;

        return RenewRecoveryCodesAsync(userId, cancellationToken);
    }

    public Task<IReadOnlyList<string>> RenewRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = _accounts[userId];
        account.RecoveryCodes.Clear();
        account.RecoveryCodes.AddRange(Enumerable.Range(1, 10).Select(number => $"CODE-{++_tokenCount:D4}"));

        return Task.FromResult<IReadOnlyList<string>>([.. account.RecoveryCodes]);
    }

    public Task<bool> RedeemRecoveryCodeAsync(Guid userId, string code, CancellationToken cancellationToken = default) =>
        Task.FromResult(_accounts[userId].RecoveryCodes.Remove(code.ToUpperInvariant()));

    public Task DisableTwoFactorAsync(Guid userId, bool setUpAtNextSignIn, CancellationToken cancellationToken = default)
    {
        var account = _accounts[userId];
        account.TwoFactorEnabled = false;
        account.AuthenticatorKey = null;
        account.RecoveryCodes.Clear();
        account.GraceSignInsUsed = setUpAtNextSignIn ? SchoolSettings.MaxTwoFactorGraceSignIns + 1 : 0;

        return Task.CompletedTask;
    }

    public Task<int> CountGraceSignInAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = _accounts[userId];
        account.GraceSignInsUsed = Math.Min(account.GraceSignInsUsed + 1, SchoolSettings.MaxTwoFactorGraceSignIns + 1);

        return Task.FromResult(account.GraceSignInsUsed);
    }

    /// <summary>Connects an authenticator app to the account, as if the user had confirmed it.</summary>
    public IReadOnlyList<string> EnableTwoFactor(Guid userId)
    {
        _accounts[userId].AuthenticatorKey = "KEY";

        return EnableTwoFactorAsync(userId).Result;
    }

    private static DateTime? Count(Account account, LockoutRules rules)
    {
        account.FailedSignIns++;
        if (account.FailedSignIns < rules.MaxFailedSignIns)
            return null;

        account.FailedSignIns = 0;
        account.IsLockedOut = true;
        account.LockedUntilUtc = Now + rules.Duration;

        return account.LockedUntilUtc;
    }

    /// <summary>Adds an account that exists before the test acts.</summary>
    public void Seed(Guid userId, Email email) => _accounts.Add(userId, new Account(email));

    /// <summary>Marks the account as activated, as if the user had accepted the invitation.</summary>
    public void Activate(Guid userId, string password)
    {
        _accounts[userId].Password = password;
        _accounts[userId].EmailConfirmed = true;
    }

    internal sealed class Account(Email email)
    {
        public Email Email { get; set; } = email;

        public string? Password { get; set; }

        public bool EmailConfirmed { get; set; }

        public bool IsLockedOut { get; set; }

        public DateTime? LockedUntilUtc { get; set; }

        public int FailedSignIns { get; set; }

        public string? AuthenticatorKey { get; set; }

        public bool TwoFactorEnabled { get; set; }

        public int GraceSignInsUsed { get; set; }

        public List<string> RecoveryCodes { get; } = [];

        public List<string> InvitationTokens { get; } = [];

        public List<string> ResetTokens { get; } = [];

        public List<(string Token, Email NewEmail)> EmailChangeTokens { get; } = [];
    }
}
