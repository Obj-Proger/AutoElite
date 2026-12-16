using AutoElite.Application.Users.Authentication;
using AutoElite.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace AutoElite.Infrastructure.Tests.Authentication;

public sealed class RefreshTokenStoreTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly TimeSpan _lifetime = TimeSpan.FromDays(30);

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

    /// <summary>Runs one request with the store and saves it.</summary>
    private async Task<T> RequestAsync<T>(Func<RefreshTokenStore, Task<T>> action)
    {
        await using var context = database.CreateContext();
        var result = await action(new RefreshTokenStore(context));
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);

        return result;
    }

    private static RefreshTokenSession NewSession(Guid userId, string? deviceName = "Pixel 8") =>
        new(userId, Guid.CreateVersion7(), Now, deviceName, "203.0.113.7");

    private Task<string> IssueAsync(Guid userId) => IssueAsync(NewSession(userId));

    private Task<string> IssueAsync(RefreshTokenSession session, DateTime? utcNow = null) =>
        RequestAsync(async store => (await store.IssueAsync(session, utcNow ?? Now, _lifetime, CancellationToken)).Value);

    private async Task<Guid?> RedeemAsync(string token, DateTime? utcNow = null) =>
        (await RedeemSessionAsync(token, utcNow))?.UserId;

    private Task<RefreshTokenSession?> RedeemSessionAsync(string token, DateTime? utcNow = null) =>
        RequestAsync(store => store.RedeemAsync(token, utcNow ?? Now, CancellationToken));

    [Fact]
    public async Task Issue_StoresOnlyTheHashOfTheToken()
    {
        var userId = await SaveUserAsync();

        var issued = await RequestAsync(store => store.IssueAsync(NewSession(userId), Now, _lifetime, CancellationToken));

        issued.ExpiresAtUtc.Should().Be(Now.AddDays(30));
        await using var context = database.CreateContext();
        var stored = await context.Set<RefreshToken>().SingleAsync(token => token.UserId == userId, CancellationToken);
        stored.TokenHash.Should().HaveLength(RefreshToken.HashLength).And.NotContain(issued.Value);
    }

    [Fact]
    public async Task Redeem_ValidToken_ReturnsTheUserOnce()
    {
        var userId = await SaveUserAsync();
        var token = await IssueAsync(userId);

        (await RedeemAsync(token)).Should().Be(userId);
        (await RedeemAsync("unknown")).Should().BeNull();
    }

    [Fact]
    public async Task Redeem_UsedToken_RevokesEveryTokenOfTheUser()
    {
        var userId = await SaveUserAsync();
        var stolen = await IssueAsync(userId);
        (await RedeemAsync(stolen)).Should().Be(userId);
        var current = await IssueAsync(userId);

        await using (var context = database.CreateContext())
        {
            // The request fails, so it is not saved; the revocation must hold anyway.
            (await new RefreshTokenStore(context).RedeemAsync(stolen, Now, CancellationToken)).Should().BeNull();
        }

        (await RedeemAsync(current)).Should().BeNull();
    }

    [Fact]
    public async Task Redeem_ExpiredOrRevokedToken_ReturnsNull()
    {
        var userId = await SaveUserAsync();
        var expired = await IssueAsync(userId);
        var revoked = await IssueAsync(userId);
        await RequestAsync(async store =>
        {
            await store.RevokeAsync(revoked, Now, CancellationToken);
            await store.RevokeAsync("unknown", Now, CancellationToken);

            return true;
        });

        (await RedeemAsync(expired, Now.AddDays(31))).Should().BeNull();
        (await RedeemAsync(revoked)).Should().BeNull();
    }

    [Fact]
    public async Task RevokeAll_EndsEverySessionOfTheUserOnly()
    {
        var userId = await SaveUserAsync();
        var otherUserId = await SaveUserAsync();
        var first = await IssueAsync(userId);
        var second = await IssueAsync(userId);
        var other = await IssueAsync(otherUserId);

        await RequestAsync(async store =>
        {
            await store.RevokeAllAsync(userId, Now, CancellationToken);

            return true;
        });

        (await RedeemAsync(first)).Should().BeNull();
        (await RedeemAsync(second)).Should().BeNull();
        (await RedeemAsync(other)).Should().Be(otherUserId);
    }

    [Fact]
    public async Task Redeem_SameTokenInTwoRequests_LetsOnlyOneSucceed()
    {
        var userId = await SaveUserAsync();
        var token = await IssueAsync(userId);
        await using var first = database.CreateContext();
        await using var second = database.CreateContext();
        (await new RefreshTokenStore(first).RedeemAsync(token, Now, CancellationToken))!.UserId.Should().Be(userId);
        (await new RefreshTokenStore(second).RedeemAsync(token, Now, CancellationToken))!.UserId.Should().Be(userId);
        await new UnitOfWork(first).SaveChangesAsync(CancellationToken);

        var save = () => new UnitOfWork(second).SaveChangesAsync(CancellationToken);

        await save.Should().ThrowAsync<ConcurrencyConflictException>();
    }

    [Fact]
    public async Task Redeem_ReturnsTheSessionSoTheNextTokenContinuesIt()
    {
        var userId = await SaveUserAsync();
        var session = NewSession(userId);
        var first = await IssueAsync(session);

        var redeemed = await RedeemSessionAsync(first, Now.AddHours(1));
        var second = await IssueAsync(redeemed!, Now.AddHours(1));

        redeemed.Should().Be(session);
        var sessions = await RequestAsync(store => store.GetActiveSessionsAsync(userId, Now.AddHours(2), CancellationToken));
        sessions.Should().Equal(new ActiveSession(session.SessionId, "Pixel 8", "203.0.113.7", Now, Now.AddHours(1)));
        (await RedeemAsync(second, Now.AddHours(2))).Should().Be(userId);
    }

    [Fact]
    public async Task RevokeSession_EndsOnlyThatSessionAndSaysWhetherItWasActive()
    {
        var userId = await SaveUserAsync();
        var phone = NewSession(userId);
        var laptop = NewSession(userId, "Chrome · Windows");
        var phoneToken = await IssueAsync(phone);
        var laptopToken = await IssueAsync(laptop);

        var ended = await RequestAsync(store => store.RevokeSessionAsync(userId, phone.SessionId, Now, CancellationToken));
        var again = await RequestAsync(store => store.RevokeSessionAsync(userId, phone.SessionId, Now, CancellationToken));
        var foreign = await RequestAsync(store => store.RevokeSessionAsync(Guid.CreateVersion7(), laptop.SessionId, Now, CancellationToken));

        ended.Should().BeTrue();
        again.Should().BeFalse();
        foreign.Should().BeFalse();
        (await RedeemAsync(phoneToken)).Should().BeNull();
        (await RedeemAsync(laptopToken)).Should().Be(userId);
    }

    [Fact]
    public async Task RevokeOtherSessions_KeepsTheCurrentOne()
    {
        var userId = await SaveUserAsync();
        var current = NewSession(userId);
        var currentToken = await IssueAsync(current);
        var otherToken = await IssueAsync(NewSession(userId, "iPhone"));

        await RequestAsync(async store =>
        {
            await store.RevokeOtherSessionsAsync(userId, current.SessionId, Now, CancellationToken);

            return true;
        });

        (await RedeemAsync(otherToken)).Should().BeNull();
        (await RedeemAsync(currentToken)).Should().Be(userId);
    }
}
