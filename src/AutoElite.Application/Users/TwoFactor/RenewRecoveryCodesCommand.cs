namespace AutoElite.Application.Users.TwoFactor;

/// <summary>Issues new recovery codes in place of the earlier ones, after a code from the app proves the phone is at hand.</summary>
/// <param name="Code">The six digits the app shows.</param>
public sealed record RenewRecoveryCodesCommand(string? Code) : ICommand<RecoveryCodes>;
