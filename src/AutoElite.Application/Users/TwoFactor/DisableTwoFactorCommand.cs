namespace AutoElite.Application.Users.TwoFactor;

/// <summary>
/// Stops asking the signed-in user for a code, when the school does not require it of their roles. A code from the app
/// proves that the owner of the phone asks; the devices marked as the user's own are forgotten.
/// </summary>
/// <param name="Code">The six digits the app shows.</param>
public sealed record DisableTwoFactorCommand(string? Code) : ICommand;
