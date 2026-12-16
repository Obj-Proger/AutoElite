using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AutoElite.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AutoElite.API.Tests.Controllers;

/// <summary>
/// Signing in with the code of an authenticator app: the setup, the code step, remembered devices, recovery codes, the
/// sign-ins left without a code, and what the administrator sees and does about the access of a user.
/// </summary>
[Collection(nameof(ApiCollection))]
public sealed class SignInSecurityTests(ApiFactory api)
{
    private const string DeviceCookieName = "__Secure-AutoElite-Device";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static async Task<JsonElement> LoginAsync(HttpClient client, string email, string? trustedDevice = null)
    {
        using var login = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Email = email, Password = ApiFactory.Password, DeviceName = "Pixel 8", TrustedDevice = trustedDevice },
            CancellationToken);
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        return await login.ReadJsonAsync();
    }

    private static Task<HttpResponseMessage> CodeAsync(HttpClient client, JsonElement step, string code, bool rememberDevice = false) =>
        client.PostAsJsonAsync(
            "/api/v1/auth/login/code",
            new
            {
                Challenge = step.GetProperty("challenge").GetProperty("value").GetString(),
                Code = code,
                RememberDevice = rememberDevice,
                DeviceName = "Pixel 8"
            },
            CancellationToken);

    private static string Status(JsonElement outcome) => outcome.GetProperty("status").GetString()!;

    private static HttpClient Bearer(HttpClient client, JsonElement outcome)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", outcome.GetProperty("tokens").GetProperty("accessToken").GetProperty("value").GetString());

        return client;
    }

    /// <summary>Connects the authenticator app of the signed-in user and gives its key and the recovery codes.</summary>
    private static async Task<(string Key, string[] RecoveryCodes)> SetUpCodeAsync(HttpClient client)
    {
        using var setup = await client.PostAsync("/api/v1/me/two-factor/setup", null, CancellationToken);
        setup.StatusCode.Should().Be(HttpStatusCode.OK);
        var setupKey = await setup.ReadJsonAsync();
        var key = setupKey.GetProperty("key").GetString()!;
        setupKey.GetProperty("authenticatorUri").GetString().Should().StartWith("otpauth://totp/").And.Contain($"secret={key}");

        using var enabled = await client.PostAsJsonAsync("/api/v1/me/two-factor", new { Code = TestTotp.Code(key) }, CancellationToken);
        enabled.StatusCode.Should().Be(HttpStatusCode.OK);
        var codes = (await enabled.ReadJsonAsync()).GetProperty("codes").EnumerateArray().Select(code => code.GetString()!).ToArray();

        return (key, codes);
    }

    [Fact]
    public async Task UserWithTheApp_SignsInWithTheCode_OnceOnARememberedDevice_AndWithARecoveryCode()
    {
        var (client, user) = await api.SignInAsync(UserRole.Student);
        var (key, recoveryCodes) = await SetUpCodeAsync(client);
        recoveryCodes.Should().HaveCount(10);
        (await client.GetJsonAsync("/api/v1/me/two-factor")).GetProperty("enabled").GetBoolean().Should().BeTrue();

        using var phone = api.CreateClient();
        var step = await LoginAsync(phone, user.Email);
        Status(step).Should().Be("CodeRequired");
        step.GetProperty("tokens").ValueKind.Should().Be(JsonValueKind.Null);

        using (var wrong = await CodeAsync(phone, step, TestTotp.Code(key, DateTimeOffset.UtcNow.AddMinutes(10))))
        {
            wrong.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await wrong.ReadJsonAsync()).GetProperty("code").GetString().Should().Be("Account.CodeInvalid");
        }

        using var right = await CodeAsync(phone, step, TestTotp.Code(key), rememberDevice: true);
        right.StatusCode.Should().Be(HttpStatusCode.OK);
        var signedIn = await right.ReadJsonAsync();
        Status(signedIn).Should().Be("SignedIn");
        var trustedDevice = signedIn.GetProperty("trustedDevice").GetProperty("value").GetString();
        (await Bearer(phone, signedIn).GetJsonAsync("/api/v1/me/sessions")).EnumerateArray()
            .Should().Contain(session => session.GetProperty("deviceName").GetString() == "Pixel 8");

        using (var closed = await CodeAsync(api.CreateClient(), step, TestTotp.Code(key)))
            (await closed.ReadJsonAsync()).GetProperty("code").GetString().Should().Be("Account.SignInChallengeInvalid");

        Status(await LoginAsync(api.CreateClient(), user.Email, trustedDevice)).Should().Be("SignedIn");

        using var laptop = api.CreateClient();
        using var recovered = await CodeAsync(laptop, await LoginAsync(laptop, user.Email), recoveryCodes[0]);
        Status(await recovered.ReadJsonAsync()).Should().Be("SignedIn");
        (await client.GetJsonAsync("/api/v1/me/two-factor")).GetProperty("recoveryCodesLeft").GetInt32().Should().Be(9);
    }

    [Fact]
    public async Task Website_RemembersTheBrowserInACookieOfItsOwn()
    {
        var (client, user) = await api.SignInAsync(UserRole.Student);
        var (key, _) = await SetUpCodeAsync(client);
        using var website = api.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        website.DefaultRequestHeaders.Add("X-AutoElite-Client", "browser");

        using var login = await website.PostAsJsonAsync(
            "/api/v1/auth/browser/login", new { user.Email, Password = ApiFactory.Password }, CancellationToken);
        var step = await login.ReadJsonAsync();
        Status(step).Should().Be("CodeRequired");
        using var code = await website.PostAsJsonAsync(
            "/api/v1/auth/browser/login/code",
            new { Challenge = step.GetProperty("challenge").GetProperty("value").GetString(), Code = TestTotp.Code(key), RememberDevice = true },
            CancellationToken);
        Status(await code.ReadJsonAsync()).Should().Be("SignedIn");
        var deviceCookie = code.Headers.GetValues("Set-Cookie")
            .Single(cookie => cookie.StartsWith(DeviceCookieName + "=", StringComparison.Ordinal));
        deviceCookie.ToUpperInvariant().Should().Contain("HTTPONLY").And.Contain("PATH=/API/V1/AUTH/BROWSER");

        using var again = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/browser/login")
        {
            Content = JsonContent.Create(new { user.Email, Password = ApiFactory.Password }),
            Headers = { { "Cookie", deviceCookie.Split(';')[0] } }
        };
        using var remembered = await website.SendAsync(again, CancellationToken);
        Status(await remembered.ReadJsonAsync()).Should().Be("SignedIn");
    }

    [Fact]
    public async Task UserWhoMustUseTheCode_SignsInAFewTimesWithout_ThenOnlySetsItUp()
    {
        var user = await api.InviteAsync(UserRole.Manager);
        using var first = await api.SignInRegisteredAsync(user.UserId, user.Email);
        var status = await first.GetJsonAsync("/api/v1/me/two-factor");
        status.GetProperty("required").GetBoolean().Should().BeTrue();
        status.GetProperty("graceSignInsLeft").GetInt32().Should().Be(2);

        JsonElement outcome = default;
        for (var signIn = 0; signIn < 3; signIn++)
            outcome = await LoginAsync(api.CreateClient(), user.Email);
        var refreshToken = outcome.GetProperty("tokens").GetProperty("refreshToken").GetProperty("value").GetString();

        using var restricted = Bearer(api.CreateClient(), outcome);
        using (var leads = await restricted.GetAsync("/api/v1/leads", CancellationToken))
        {
            leads.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await leads.ReadJsonAsync()).GetProperty("code").GetString().Should().Be("Auth.TwoFactorSetupRequired");
        }

        (await restricted.GetJsonAsync("/api/v1/me")).GetProperty("mustSetUpTwoFactor").GetBoolean().Should().BeTrue();
        await SetUpCodeAsync(restricted);

        // The session goes on with a token that is no longer restricted.
        using var renewed = await api.CreateClient().PostAsJsonAsync("/api/v1/auth/refresh", new { RefreshToken = refreshToken }, CancellationToken);
        renewed.StatusCode.Should().Be(HttpStatusCode.OK);
        var tokens = await renewed.ReadJsonAsync();
        using var full = api.CreateClient();
        full.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", tokens.GetProperty("accessToken").GetProperty("value").GetString());
        (await full.GetJsonAsync("/api/v1/me")).GetProperty("mustSetUpTwoFactor").GetBoolean().Should().BeFalse();
        using var disable = await full.PostAsJsonAsync("/api/v1/me/two-factor/disable", new { Code = "000000" }, CancellationToken);
        (await disable.ReadJsonAsync()).GetProperty("code").GetString().Should().Be("Account.TwoFactorRequired");
    }

    [Fact]
    public async Task Administrator_SeesTheAccessOfAUser_UnlocksIt_ResetsTheCode_AndEndsTheSessions()
    {
        var (administrator, _) = await api.SignInAsync(UserRole.Administrator);
        var (client, user) = await api.SignInAsync(UserRole.Student);
        await SetUpCodeAsync(client);
        using var stranger = api.CreateClient();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var wrong = await stranger.PostAsJsonAsync(
                "/api/v1/auth/login", new { user.Email, Password = "Not-the-password-1" }, CancellationToken);
        }

        var access = await administrator.GetJsonAsync($"/api/v1/users/{user.UserId}/access");
        access.GetProperty("lockedUntilUtc").ValueKind.Should().Be(JsonValueKind.String);
        access.GetProperty("twoFactorEnabled").GetBoolean().Should().BeTrue();
        access.GetProperty("activeSessions").GetInt32().Should().Be(1);
        Status(await LoginAsync(api.CreateClient(), user.Email)).Should().Be("LockedOut");

        using (var unlock = await administrator.PostAsync($"/api/v1/users/{user.UserId}/access/unlock", null, CancellationToken))
            unlock.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using (var reset = await administrator.PostAsync($"/api/v1/users/{user.UserId}/access/two-factor/reset", null, CancellationToken))
            reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using (var end = await administrator.DeleteAsync($"/api/v1/users/{user.UserId}/access/sessions", CancellationToken))
            end.StatusCode.Should().Be(HttpStatusCode.NoContent);

        access = await administrator.GetJsonAsync($"/api/v1/users/{user.UserId}/access");
        access.GetProperty("lockedUntilUtc").ValueKind.Should().Be(JsonValueKind.Null);
        access.GetProperty("twoFactorEnabled").GetBoolean().Should().BeFalse();
        access.GetProperty("activeSessions").GetInt32().Should().Be(0);
        Status(await LoginAsync(api.CreateClient(), user.Email)).Should().Be("SignedIn");
    }

    [Fact]
    public async Task Administrator_ReadsWhoOpenedTheDataOfAUser_AndExportsIt()
    {
        var (administrator, _) = await api.SignInAsync(UserRole.Administrator);
        var (viewer, viewerUser) = await api.SignInAsync(UserRole.Administrator);
        var student = await api.InviteAsync(UserRole.Student);
        (await viewer.GetJsonAsync($"/api/v1/users/{student.UserId}")).GetProperty("id").GetGuid().Should().Be(student.UserId);

        var log = await administrator.WaitForJsonAsync(
            $"/api/v1/access-log?subjectUserId={student.UserId}", page => page.GetProperty("totalCount").GetInt32() > 0);
        var entry = log.GetProperty("items").EnumerateArray().Single();
        entry.GetProperty("userId").GetGuid().Should().Be(viewerUser.UserId);
        entry.GetProperty("action").GetString().Should().Be("ViewUserCard");
        entry.GetProperty("userRoles").EnumerateArray().Select(role => role.GetString()).Should().Equal("Administrator");

        using var export = await administrator.GetAsync(
            $"/api/v1/access-log/export?format=Excel&subjectUserId={student.UserId}", CancellationToken);
        export.StatusCode.Should().Be(HttpStatusCode.OK);
        export.Content.Headers.ContentType!.MediaType.Should().Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        var exported = await administrator.WaitForJsonAsync(
            $"/api/v1/access-log?subjectUserId={student.UserId}&kind=Export", page => page.GetProperty("totalCount").GetInt32() > 0);
        exported.GetProperty("items")[0].GetProperty("action").GetString().Should().Be("ExportAccessLog");

        using var student403 = await (await api.SignedInClientAsync(UserRole.Manager)).GetAsync("/api/v1/access-log", CancellationToken);
        student403.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_PublishesTheAgreement_WhichAUserAccepts()
    {
        var (administrator, _) = await api.SignInAsync(UserRole.Administrator);
        using var defaultResponse = await administrator.GetAsync("/api/v1/settings/signature-agreement/default", CancellationToken);
        var defaultText = await defaultResponse.Content.ReadAsStringAsync(CancellationToken);
        defaultText.Should().NotBeNullOrWhiteSpace();
        using var published = await administrator.PostAsJsonAsync(
            "/api/v1/settings/signature-agreement", new { Text = defaultText }, CancellationToken);
        var edition = await published.Content.ReadFromJsonAsync<int>(CancellationToken);
        var (student, _) = await api.SignInAsync(UserRole.Student);

        (await student.GetJsonAsync("/api/v1/me")).GetProperty("signatureAgreementToAccept").GetInt32().Should().Be(edition);
        var agreement = await student.GetJsonAsync("/api/v1/me/signature-agreement");
        agreement.GetProperty("edition").GetInt32().Should().Be(edition);
        agreement.GetProperty("acceptedAtUtc").ValueKind.Should().Be(JsonValueKind.Null);

        using (var outdated = await student.PostAsJsonAsync("/api/v1/me/signature-agreement", new { Edition = edition - 1 }, CancellationToken))
            (await outdated.ReadJsonAsync()).GetProperty("code").GetString().Should().Be("SignatureAgreement.EditionOutdated");
        using (var accepted = await student.PostAsJsonAsync("/api/v1/me/signature-agreement", new { Edition = edition }, CancellationToken))
            accepted.StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await student.GetJsonAsync("/api/v1/me")).GetProperty("signatureAgreementToAccept").ValueKind.Should().Be(JsonValueKind.Null);
        var editions = await administrator.GetJsonAsync("/api/v1/settings/signature-agreement");
        editions.GetProperty("editions")[0].GetProperty("edition").GetInt32().Should().Be(edition);
        editions.GetProperty("editions")[0].GetProperty("acceptedCount").GetInt32().Should().BeGreaterThanOrEqualTo(1);
    }
}
