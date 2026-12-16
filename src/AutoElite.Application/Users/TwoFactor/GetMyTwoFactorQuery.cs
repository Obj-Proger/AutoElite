namespace AutoElite.Application.Users.TwoFactor;

/// <summary>Reads how the signed-in user signs in with a code; allowed before a required app is connected.</summary>
[AllowBeforeTwoFactorSetup]
public sealed record GetMyTwoFactorQuery : IQuery<TwoFactorStatus>;
