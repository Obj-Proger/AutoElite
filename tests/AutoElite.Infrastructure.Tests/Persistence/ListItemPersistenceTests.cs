using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Persistence.Queries;
using AutoElite.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AutoElite.Infrastructure.Tests.Persistence;

public sealed class ListItemPersistenceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    // Every test names the items it adds with a marker of its own, so that the tests do not depend on each other.
    private readonly string _marker = Guid.NewGuid().ToString("N")[..12];

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static DateTime Now => FixedClock.Default.UtcNow;

    private async Task SaveAsync(params object[] records)
    {
        await using var context = database.CreateContext();
        context.AddRange(records);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
    }

    [Fact]
    public async Task Migration_StoresTheBuiltInItemsInTheirOrder()
    {
        await using var context = database.CreateContext();
        var repository = new ListItemRepository(context);

        var sources = await repository.GetListAsync(SchoolList.LeadSources, CancellationToken);
        var reasons = await repository.GetListAsync(SchoolList.LostReasons, CancellationToken);

        sources.Where(item => item.IsBuiltIn).Select(item => (item.Id, item.Code, item.IsSystem)).Should().Equal(
            BuiltInListItems.All.Where(item => item.List == SchoolList.LeadSources).Select(item => (item.Id, (string?)item.Code, item.IsSystem)));
        reasons.Where(item => item.IsBuiltIn).Select(item => item.Id).Should().Equal(
            BuiltInListItems.All.Where(item => item.List == SchoolList.LostReasons).Select(item => item.Id));
    }

    [Fact]
    public async Task Save_CustomItem_KeepsItsNameOrderAndHiddenState()
    {
        var item = ListItem.Create(SchoolList.LeadSources, $"Выставка {_marker}", 100).Value;
        await SaveAsync(item);

        await using (var context = database.CreateContext())
        {
            var tracked = (await new ListItemRepository(context).GetByIdAsync(item.Id, CancellationToken))!;
            tracked.Hide().IsSuccess.Should().BeTrue();
            tracked.MoveTo(101);
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await using var reading = database.CreateContext();
        var loaded = await reading.Set<ListItem>().AsNoTracking().SingleAsync(stored => stored.Id == item.Id, CancellationToken);
        loaded.CustomName.Should().Be($"Выставка {_marker}");
        loaded.Code.Should().BeNull();
        loaded.IsHidden.Should().BeTrue();
        loaded.SortOrder.Should().Be(101);
    }

    [Fact]
    public async Task CountUses_CountsTheLeadsOfASourceOrReason()
    {
        var source = ListItem.Create(SchoolList.LeadSources, $"Источник {_marker}", 100).Value;
        var reason = ListItem.Create(SchoolList.LostReasons, $"Причина {_marker}", 100).Value;
        await SaveAsync(source, reason);
        var first = Lead.Create("Анна", PhoneNumber.Create("+79991112233").Value, null, source, null, null, null, null, Now).Value;
        var second = Lead.Create("Борис", PhoneNumber.Create("+79991112244").Value, null, source, null, null, null, null, Now).Value;
        second.MarkLost(reason, null, null, Now).IsSuccess.Should().BeTrue();
        await SaveAsync(first, second);
        await using var context = database.CreateContext();
        var repository = new ListItemRepository(context);

        (await repository.CountUsesAsync(source, CancellationToken)).Should().Be(2);
        (await repository.CountUsesAsync(reason, CancellationToken)).Should().Be(1);

        var usages = await new ListItemQueries(context).GetItemsAsync(SchoolList.LostReasons, CancellationToken);
        usages.Single(usage => usage.Item.Id == reason.Id).UsageCount.Should().Be(1);
    }

    [Fact]
    public async Task Remove_UnusedItem_DeletesIt()
    {
        var item = ListItem.Create(SchoolList.LostReasons, $"Удаляемая {_marker}", 100).Value;
        await SaveAsync(item);

        await using (var context = database.CreateContext())
        {
            var repository = new ListItemRepository(context);
            repository.Remove((await repository.GetByIdAsync(item.Id, CancellationToken))!);
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await using var reading = database.CreateContext();
        (await reading.Set<ListItem>().AnyAsync(stored => stored.Id == item.Id, CancellationToken)).Should().BeFalse();
    }

    [Fact]
    public async Task Delete_ItemInUse_IsRefusedByTheDatabase()
    {
        var item = ListItem.Create(SchoolList.LeadSources, $"Занятый {_marker}", 100).Value;
        await SaveAsync(item);
        var lead = Lead.Create("Анна", PhoneNumber.Create("+79991112233").Value, null, item, null, null, null, null, Now).Value;
        await SaveAsync(lead);
        await using var context = database.CreateContext();

        var delete = () => context.Set<ListItem>().Where(stored => stored.Id == item.Id).ExecuteDeleteAsync(CancellationToken);

        (await delete.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be(PostgresErrorCodes.RestrictViolation);
    }

    [Fact]
    public async Task Save_SecondItemWithTheCodeOfABuiltInOne_IsRefused()
    {
        await using var context = database.CreateContext();

        var insert = () => context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO list_items (id, list, code, sort_order, is_system, is_hidden, created_at_utc)
            VALUES ({Guid.CreateVersion7()}, 'LeadSources', 'Website', 99, FALSE, FALSE, now())
            """,
            CancellationToken);

        (await insert.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be(PostgresErrorCodes.UniqueViolation);
    }
}
