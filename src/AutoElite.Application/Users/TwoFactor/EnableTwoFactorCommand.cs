namespace AutoElite.Application.Users.TwoFactor;

/// <summary>
/// Confirms the app connected by <see cref="StartTwoFactorSetupCommand"/> with a code from it: sign-in asks for a code
/// from then on. The client renews its session afterwards, since the access token of a user who had to connect the app
/// allows nothing else.
/// </summary>
/// <param name="Code">The six digits the app shows.</param>
[AllowBeforeTwoFactorSetup]
public sealed record EnableTwoFactorCommand(string? Code) : ICommand<RecoveryCodes>;
