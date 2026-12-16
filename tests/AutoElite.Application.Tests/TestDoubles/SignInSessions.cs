using AutoElite.Application.Settings;
using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>Builds the <see cref="SessionIssuer"/> of a test from its fakes.</summary>
internal static class SignInSessions
{
    public static SessionIssuer Issuer(
        FakeUserRoleRepository roles,
        FakeRefreshTokenStore refreshTokens,
        FakeIdentityService identity,
        FakeSchoolSettingsRepository? settings = null,
        FakeAccessTokenFactory? accessTokens = null) =>
        new(
            roles,
            accessTokens ?? new FakeAccessTokenFactory(),
            refreshTokens,
            identity,
            new SchoolSettingsProvider(settings ?? new FakeSchoolSettingsRepository()),
            new FakeClientContext());

    /// <summary>A session of the user, as sign-in starts it.</summary>
    public static RefreshTokenSession Session(Guid userId, string? deviceName = "Pixel 8") =>
        new(userId, Guid.CreateVersion7(), TestData.Now, deviceName, "203.0.113.7");
}

/// <summary>The lifetime of the refresh tokens the tests issue themselves.</summary>
internal static class TestTokens
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);
}
