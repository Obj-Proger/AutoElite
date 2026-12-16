namespace AutoElite.Application.Users.TwoFactor;

/// <summary>
/// Starts connecting an authenticator app: gives a new key, which replaces the key of an earlier attempt. Sign-in does
/// not ask for a code until <see cref="EnableTwoFactorCommand"/> confirms it.
/// </summary>
[AllowBeforeTwoFactorSetup]
public sealed record StartTwoFactorSetupCommand : ICommand<TwoFactorSetupKey>;
