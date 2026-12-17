using System.Net.Http.Headers;
using System.Net.Http.Json;
using AutoElite.API.DemoData;
using AutoElite.Application.Common.Abstractions;
using AutoElite.Application.PrivacyPolicies;
using AutoElite.Application.Users;
using AutoElite.Application.Users.Authentication;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace AutoElite.API.Tests;

/// <summary>
/// The API as it runs, on a database of its own that the host creates with the migrations when it starts, with the
/// settings a deployment gives it: test keys, and folders of its own for the files and the outgoing mail. One host
/// serves the whole run (<see cref="ApiCollection"/>), so each test uses records of its own.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>The password of the users that the tests sign in.</summary>
    public const string Password = "Correct-horse-7";

    // 32 bytes of 0x02 in Base64, the chat key of the tests.
    private const string ChatKey = "AgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgI=";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"autoelite-api-tests-{Guid.NewGuid():N}");

    private string _connectionString = null!;

    /// <inheritdoc />
    public async ValueTask InitializeAsync() =>
        _connectionString = await TestPostgreSql.CreateDatabaseAsync(TestContext.Current.CancellationToken);

    /// <inheritdoc />
    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await TestPostgreSql.DropDatabaseAsync(_connectionString);
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// Registers a user with roles and a sign-in account, as an invitation does, and makes the token of the invitation
    /// the user would get by email.
    /// </summary>
    /// <param name="roles">The roles of the user.</param>
    /// <returns>The user, the address and the token of the invitation.</returns>
    public async Task<InvitedUser> InviteAsync(params UserRole[] roles)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var user = User.Create(
                FullName.Create("Тестов", "Тест").Value,
                Email.Create($"{Guid.NewGuid():N}@example.com").Value,
                null,
                null,
                DateTime.UtcNow)
            .Value;

        // An adult, so that contracts can be drawn up for the user without a legal representative.
        user.SetBirthDate(new DateOnly(2000, 1, 1), DateOnly.FromDateTime(DateTime.UtcNow)).IsSuccess.Should().BeTrue();

        await using (var scope = Services.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            services.GetRequiredService<IUserRepository>().Add(user);
            foreach (var role in roles)
                services.GetRequiredService<IUserRoleRepository>().Add(UserRoleAssignment.Create(user.Id, role).Value);

            await services.GetRequiredService<IIdentityService>().CreateAccountAsync(user.Id, user.Email, cancellationToken);
            await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);
        }

        return new InvitedUser(user.Id, user.Email.Value, await InvitationTokenAsync(user.Id));
    }

    /// <summary>
    /// Registers a user with roles, accepts the invitation and signs in through the API, and gives a client that sends
    /// the access token of the session with every request.
    /// </summary>
    /// <param name="roles">The roles of the user.</param>
    /// <returns>The client of the user and the user.</returns>
    public async Task<(HttpClient Client, InvitedUser User)> SignInAsync(params UserRole[] roles)
    {
        var user = await InviteAsync(roles);

        return (await SignInInvitedAsync(user), user);
    }

    /// <summary>
    /// Signs in a user the application registered, such as the student of a converted lead: makes the token the
    /// invitation email carries, accepts the invitation and signs in through the API.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="email">The email address of the user.</param>
    /// <returns>The client of the user.</returns>
    public async Task<HttpClient> SignInRegisteredAsync(Guid userId, string email) =>
        await SignInInvitedAsync(new InvitedUser(userId, email, await InvitationTokenAsync(userId)));

    /// <summary>Signs in a new user with roles, as <see cref="SignInAsync"/> does, and gives only the client.</summary>
    /// <param name="roles">The roles of the user.</param>
    /// <returns>The client of the user.</returns>
    public async Task<HttpClient> SignedInClientAsync(params UserRole[] roles) => (await SignInAsync(roles)).Client;

    /// <summary>
    /// Gives the current version of the privacy policy that the request form asks consent to, publishing a sample one
    /// first if the school has none yet, as its administrator would.
    /// </summary>
    /// <returns>The number of the current version.</returns>
    public async Task<int> PrivacyPolicyVersionAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var scope = Services.CreateAsyncScope();
        var policies = scope.ServiceProvider.GetRequiredService<IPrivacyPolicyRepository>();
        if (await policies.GetCurrentAsync(cancellationToken) is { } current)
            return current.Version;

        var policy = PrivacyPolicy.Publish(null, "Политика обработки персональных данных для тестов.", DateTime.UtcNow).Value;
        policies.Add(policy);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);

        return policy.Version;
    }

    private async Task<int?> CurrentPrivacyPolicyVersionAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var current = await scope.ServiceProvider.GetRequiredService<IPrivacyPolicyRepository>()
            .GetCurrentAsync(TestContext.Current.CancellationToken);

        return current?.Version;
    }

    private async Task<string> InvitationTokenAsync(Guid userId)
    {
        await using var scope = Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IIdentityService>()
            .GenerateInvitationTokenAsync(userId, TestContext.Current.CancellationToken);
    }

    private async Task<HttpClient> SignInInvitedAsync(InvitedUser user)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var client = CreateClient();

        // The user agrees to the privacy policy once a test has published one, as the invitation form asks.
        var consentedPolicyVersion = await CurrentPrivacyPolicyVersionAsync();
        using var accepted = await client.PostAsJsonAsync(
            "/api/v1/auth/invitation",
            new { user.UserId, Token = user.InvitationToken, Password, ConsentedPolicyVersion = consentedPolicyVersion },
            cancellationToken);
        accepted.EnsureSuccessStatusCode();
        using var login = await client.PostAsJsonAsync(
            "/api/v1/auth/login", new { user.Email, Password }, cancellationToken);
        login.EnsureSuccessStatusCode();
        var outcome = await login.Content.ReadFromJsonAsync<SignInOutcome>(ApiJson.Options, cancellationToken);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", outcome!.Tokens!.AccessToken.Value);

        return client;
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting($"ConnectionStrings:{Infrastructure.DependencyInjection.ConnectionStringName}", _connectionString);
        builder.UseSetting("Jwt:SigningKey", "a signing key of the API tests, longer than 32 bytes");
        builder.UseSetting("Client:BaseUrl", "http://localhost:5173");
        builder.UseSetting("ChatEncryption:CurrentKeyId", "test_1");
        builder.UseSetting("ChatEncryption:Keys:test_1", ChatKey);
        builder.UseSetting("Email:Mode", "PickupDirectory");
        builder.UseSetting("Email:FromAddress", "no-reply@autoelite.test");
        builder.UseSetting("Email:PickupDirectory", Path.Combine(_folder, "mail"));
        builder.UseSetting("FileStorage:RootPath", Path.Combine(_folder, "files"));

        // Every test client sends from the same address and the tests sign in many users, far more than a client does.
        builder.UseSetting("RateLimiting:PermitsPerMinute", "100000");
        builder.UseSetting("RateLimiting:SensitivePermitsPerMinute", "100000");

        // The outbox delivers the notifications of a test soon after its request, so that the test waits little.
        builder.UseSetting("Outbox:PollingInterval", "00:00:00.100");

        // One Hangfire worker is enough for the tests and keeps the connections to the database few.
        builder.UseSetting("BackgroundJobs:WorkerCount", "1");

        // The clock of the demo data, which the system clock is but while the demo seeder creates the past.
        builder.ConfigureTestServices(DemoClock.Register);
    }
}

/// <summary>A user registered by <see cref="ApiFactory.InviteAsync"/>.</summary>
/// <param name="UserId">The identifier of the user.</param>
/// <param name="Email">The email address, the sign-in name.</param>
/// <param name="InvitationToken">The token of the invitation link.</param>
public sealed record InvitedUser(Guid UserId, string Email, string InvitationToken);

/// <summary>The tests that share the host of <see cref="ApiFactory"/>.</summary>
[CollectionDefinition(nameof(ApiCollection))]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>;
