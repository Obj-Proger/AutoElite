using AutoElite.Infrastructure.Persistence.Queries;
using AutoElite.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AutoElite.Infrastructure.Tests.Persistence;

public sealed class SignatureAgreementPersistenceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static DateTime Now => FixedClock.Default.UtcNow;

    private static User NewUser() =>
        User.Create(FullName.Create("Иванов", "Иван").Value, Email.Create($"{Guid.NewGuid():N}@example.com").Value, null, null, Now)
            .Value;

    // The tests of the class share the database and the edition in force is the latest one, so the editions are
    // published by one test, in order.
    [Fact]
    public async Task Editions_AreNumberedAndAcceptancesFollowTheEditionInForce()
    {
        var first = User.Create(FullName.Create("Петрова", "Анна").Value, Email.Create($"{Guid.NewGuid():N}@example.com").Value, null, null, Now).Value;
        var second = NewUser();
        await using (var context = database.CreateContext(TestCurrentUser.Administrator()))
        {
            context.AddRange(first, second);
            var repository = new SignatureAgreementRepository(context);
            (await repository.GetCurrentAsync(CancellationToken)).Should().BeNull();
            var edition = SignatureAgreement.Publish(null, "First", Now).Value;
            repository.Add(edition);
            repository.Add(SignatureAgreementAcceptance.Record(first.Id, edition, Now.AddMinutes(1), "203.0.113.7", "Pixel 8"));
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await using (var context = database.CreateContext(TestCurrentUser.Administrator()))
        {
            var repository = new SignatureAgreementRepository(context);
            var current = (await repository.GetCurrentAsync(CancellationToken))!;
            current.Text.Should().Be("First");
            var latest = (await repository.GetLatestAcceptanceAsync(first.Id, CancellationToken))!;
            latest.AgreementId.Should().Be(current.Id);
            latest.Address.Should().Be("203.0.113.7");
            latest.DeviceName.Should().Be("Pixel 8");
            (await repository.GetLatestAcceptanceAsync(second.Id, CancellationToken)).Should().BeNull();

            var next = SignatureAgreement.Publish(current, "Second", Now.AddDays(1)).Value;
            repository.Add(next);
            repository.Add(SignatureAgreementAcceptance.Record(second.Id, next, Now.AddDays(1), null, null));
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await using (var context = database.CreateContext())
        {
            (await new SignatureAgreementRepository(context).GetCurrentAsync(CancellationToken))!.Edition.Should().Be(2);
            var editions = await new SignatureAgreementQueries(context).GetEditionsAsync(CancellationToken);
            editions.Editions.Select(edition => (edition.Edition, edition.AcceptedCount)).Should().Equal((2, 1), (1, 1));
            editions.ActiveUsers.Should().BeGreaterThanOrEqualTo(2);
        }
    }

    [Fact]
    public async Task Acceptance_OfTheSameEditionTwice_IsRejectedByTheUniqueIndex()
    {
        var user = NewUser();
        var agreement = SignatureAgreement.Publish(null, "Text", Now).Value;
        await using var context = database.CreateContext();
        context.AddRange(user, agreement);
        context.AddRange(
            SignatureAgreementAcceptance.Record(user.Id, agreement, Now, null, null),
            SignatureAgreementAcceptance.Record(user.Id, agreement, Now, null, null));

        var act = () => context.SaveChangesAsync(CancellationToken);

        await act.Should().ThrowAsync<DbUpdateException>();
    }
}
