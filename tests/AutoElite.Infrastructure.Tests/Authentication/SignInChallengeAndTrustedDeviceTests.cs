using AutoElite.Application.Users.Authentication;
using AutoElite.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace AutoElite.Infrastructure.Tests.Authentication;

public sealed class SignInChallengeAndTrustedDeviceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static DateTime Now => FixedClock.Default.UtcNow;

    private async Task<Guid> SaveUserAsync()
    {
        var user = User.Create(
                FullName.Create("Иванов", "Иван").Value, Email.Create($"{Guid.NewGuid():N}@example.com").Value, null, null, Now)
            .Value;
        await using var context = database.CreateContext();
        context.Add(user);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);

        return user.Id;
    }

    private async Task<T> RequestAsync<T>(Func<AutoEliteDbContext, Task<T>> action)
    {
        await using var context = database.CreateContext();
        var result = await action(context);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);

        return result;
    }

    [Fact]
    public async Task Challenge_IsOpenUntilClosedOrExpiredAndStoredOnlyAsAHash()
    {
        var userId = await SaveUserAsync();
        var challenge = await RequestAsync(context => new SignInChallengeStore(context).CreateAsync(userId, Now, CancellationToken));
        var expired = await RequestAsync(context => new SignInChallengeStore(context).CreateAsync(userId, Now, CancellationToken));

        challenge.ExpiresAtUtc.Should().Be(Now + ISignInChallenges.Lifetime);
        (await RequestAsync(context => new SignInChallengeStore(context).FindUserAsync(challenge.Value, Now, CancellationToken)))
            .Should().Be(userId);
        (await RequestAsync(context => new SignInChallengeStore(context)
                .FindUserAsync(expired.Value, Now + ISignInChallenges.Lifetime, CancellationToken)))
            .Should().BeNull();
        (await RequestAsync(context => context.Set<SignInChallenge>().AnyAsync(stored => stored.TokenHash == challenge.Value, CancellationToken)))
            .Should().BeFalse();

        await RequestAsync(async context =>
        {
            await new SignInChallengeStore(context).CloseAsync(challenge.Value, Now, CancellationToken);

            return true;
        });

        (await RequestAsync(context => new SignInChallengeStore(context).FindUserAsync(challenge.Value, Now, CancellationToken)))
            .Should().BeNull();
    }

    [Fact]
    public async Task TrustedDevice_SparesOnlyItsUserUntilForgottenOrExpired()
    {
        var userId = await SaveUserAsync();
        var otherUserId = await SaveUserAsync();
        var device = await RequestAsync(context =>
            new TrustedDeviceStore(context).TrustAsync(userId, "Pixel 8", Now, TimeSpan.FromDays(30), CancellationToken));

        device.ExpiresAtUtc.Should().Be(Now.AddDays(30));
        (await RequestAsync(context => new TrustedDeviceStore(context).IsTrustedAsync(userId, device.Value, Now, CancellationToken)))
            .Should().BeTrue();
        (await RequestAsync(context => new TrustedDeviceStore(context).IsTrustedAsync(otherUserId, device.Value, Now, CancellationToken)))
            .Should().BeFalse();
        (await RequestAsync(context => new TrustedDeviceStore(context).IsTrustedAsync(userId, device.Value, Now.AddDays(31), CancellationToken)))
            .Should().BeFalse();
        (await RequestAsync(context => new TrustedDeviceStore(context).IsTrustedAsync(userId, null, Now, CancellationToken)))
            .Should().BeFalse();

        await RequestAsync(async context =>
        {
            await new TrustedDeviceStore(context).ForgetAllAsync(userId, Now, CancellationToken);

            return true;
        });

        (await RequestAsync(context => new TrustedDeviceStore(context).IsTrustedAsync(userId, device.Value, Now, CancellationToken)))
            .Should().BeFalse();
    }
}
