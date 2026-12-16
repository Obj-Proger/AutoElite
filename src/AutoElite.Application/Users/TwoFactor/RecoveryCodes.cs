namespace AutoElite.Application.Users.TwoFactor;

/// <summary>New single-use recovery codes, shown to the user once.</summary>
/// <param name="Codes">The codes; each lets the user sign in once without the phone.</param>
public sealed record RecoveryCodes(IReadOnlyList<string> Codes);
