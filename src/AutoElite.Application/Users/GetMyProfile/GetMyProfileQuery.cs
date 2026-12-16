namespace AutoElite.Application.Users.GetMyProfile;

/// <summary>Reads the profile of the signed-in user; allowed before a required authenticator app is connected.</summary>
[AllowBeforeTwoFactorSetup]
public sealed record GetMyProfileQuery : IQuery<UserProfile>;
