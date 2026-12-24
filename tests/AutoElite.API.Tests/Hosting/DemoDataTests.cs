using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AutoElite.API.DemoData;
using AutoElite.Application.Users.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AutoElite.API.Tests.Hosting;

/// <summary>
/// The demo data of development: every step is a command of the application on behalf of a demo user, the past ones
/// with the demo clock turned back, so a step the rules refuse would leave the data incomplete; the test runs the
/// seeder on the test server and signs in as the demo users.
/// </summary>
[Collection(nameof(ApiCollection))]
public sealed class DemoDataTests(ApiFactory api)
{
    private const string Password = "Demo-password-1";

    // A key of these tests only; the key of a development machine is a secret of its own.
    private const string AuthenticatorKey = "JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private async Task<HttpClient> SignInAsync(string name)
    {
        var client = api.CreateClient();
        using var login = await client.PostAsJsonAsync(
            "/api/v1/auth/login", new { Email = $"{name}@{DemoDataSeeder.EmailDomain}", Password }, CancellationToken);
        login.EnsureSuccessStatusCode();
        var outcome = await login.Content.ReadFromJsonAsync<SignInOutcome>(ApiJson.Options, CancellationToken);
        if (outcome!.Status == SignInStatus.CodeRequired)
        {
            // The administrator and the managers of the demo sign in with the code of the demo key.
            using var code = await client.PostAsJsonAsync(
                "/api/v1/auth/login/code",
                new { Challenge = outcome.Challenge!.Value, Code = TestTotp.Code(AuthenticatorKey) },
                CancellationToken);
            code.EnsureSuccessStatusCode();
            outcome = await code.Content.ReadFromJsonAsync<SignInOutcome>(ApiJson.Options, CancellationToken);
        }

        outcome!.Status.Should().Be(SignInStatus.SignedIn);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", outcome.Tokens!.AccessToken.Value);

        return client;
    }

    private static string Period(int fromDays, int toDays)
    {
        var now = DateTime.UtcNow;

        return $"fromUtc={Uri.EscapeDataString(now.AddDays(fromDays).ToString("O", CultureInfo.InvariantCulture))}"
            + $"&toUtc={Uri.EscapeDataString(now.AddDays(toDays).ToString("O", CultureInfo.InvariantCulture))}";
    }

    [Fact]
    public async Task DemoData_IsCreatedOnce_WithTheKit_AndTheStudentsSeeTheirLessons()
    {
        var logger = new RecordingLogger();
        var folder = Path.Combine(Path.GetTempPath(), $"autoelite-demo-{Guid.NewGuid():N}");
        var seeder = new DemoDataSeeder(
            api.Services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new DemoDataOptions { Enabled = true, Password = Password, AuthenticatorKey = AuthenticatorKey, Folder = folder }),
            api.Services.GetRequiredService<DemoClock>(),
            api.Services.GetRequiredService<IHostEnvironment>(),
            logger);

        try
        {
            await seeder.StartAsync(CancellationToken);
            await seeder.StartAsync(CancellationToken);

            logger.Errors.Should().BeEmpty();
            api.Services.GetRequiredService<DemoClock>().GetUtcNow().Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
            File.ReadAllText(Path.Combine(folder, "README.md")).Should().Contain("`student8`").And.Contain("Clarke Emily");
            File.Exists(Path.Combine(folder, "uploads", "questions-new.zip")).Should().BeTrue();
            Directory.GetFiles(Path.Combine(folder, "uploads", "avatars")).Should().HaveCount(DemoCatalog.SpareAvatars.Length);

            using var first = await SignInAsync("student1");
            using var newcomer = await SignInAsync("student3");
            using var driving = await SignInAsync("driving");
            using var manager = await SignInAsync("manager");
            (await first.GetJsonAsync($"/api/v1/me/driving-lessons?{Period(0, 60)}")).GetArrayLength().Should().Be(2);
            (await newcomer.GetJsonAsync($"/api/v1/me/driving-lessons?{Period(0, 60)}")).GetArrayLength().Should().Be(2);
            (await first.GetJsonAsync($"/api/v1/me/theory-lessons?{Period(0, 60)}")).GetArrayLength().Should().Be(9);
            (await first.GetJsonAsync($"/api/v1/me/driving-lessons?{Period(-30, 0)}")).EnumerateArray()
                .Should().Contain(lesson => lesson.GetProperty("booking").GetProperty("status").GetString() == "Completed");
            (await first.GetJsonAsync("/api/v1/me/exams")).GetArrayLength().Should().Be(3);
            (await driving.GetJsonAsync("/api/v1/me/staff-tasks?status=New")).GetProperty("items").GetArrayLength().Should().Be(3);
            var newLead = await manager.GetJsonAsync($"/api/v1/leads?status=New&search={Uri.EscapeDataString("Ковалёва")}");
            newLead.GetProperty("items").GetArrayLength().Should().Be(1);
            var lostLead = await manager.GetJsonAsync($"/api/v1/leads?status=Lost&search={Uri.EscapeDataString("Белов Игорь")}");
            lostLead.GetProperty("items").GetArrayLength().Should().Be(1);
            (await manager.GetJsonAsync("/api/v1/me/two-factor")).GetProperty("enabled").GetBoolean().Should().BeTrue();
            // The tests share one database, where another may have published a newer edition: the one in force is to accept.
            var edition = (await newcomer.GetJsonAsync("/api/v1/me/signature-agreement")).GetProperty("edition").GetInt32();
            (await newcomer.GetJsonAsync("/api/v1/me")).GetProperty("signatureAgreementToAccept").GetInt32().Should().Be(edition);
            (await first.GetJsonAsync("/api/v1/me")).GetProperty("signatureAgreementToAccept").ValueKind
                .Should().Be(System.Text.Json.JsonValueKind.Null);
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }

    // Keeps the errors the seeder logs, which tell the step that failed.
    private sealed class RecordingLogger : ILogger<DemoDataSeeder>
    {
        public List<string> Errors { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= LogLevel.Error)
                Errors.Add(formatter(state, exception));
        }
    }
}
