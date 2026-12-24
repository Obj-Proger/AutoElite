using System.Net;
using System.Text.Json;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.API.Tests.Controllers;

/// <summary>The school's lists, as the administrator edits them and the staff choose from them.</summary>
[Collection(nameof(ApiCollection))]
public sealed class ListsControllerTests(ApiFactory api)
{
    private static IEnumerable<Guid> Ids(JsonElement items) => items.EnumerateArray().Select(item => item.GetProperty("id").GetGuid());

    private static JsonElement Single(JsonElement items, Guid id) =>
        items.EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == id);

    [Fact]
    public async Task Administrator_AddsRenamesHidesReordersAndDeletesAnItem()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var name = $"Переезд {Guid.NewGuid():N}"[..20];

        var itemId = await admin.CreateAsync("/api/v1/lists/LostReasons/items", new { Name = name });
        using var renamed = await admin.SendJsonAsync(
            HttpMethod.Put, $"/api/v1/lists/LostReasons/items/{itemId}", new { Name = $"{name}!" });
        using var hidden = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/lists/LostReasons/items/{itemId}/hide");
        var items = await admin.GetJsonAsync("/api/v1/lists/LostReasons");
        var options = await admin.GetJsonAsync("/api/v1/lists/LostReasons/options");
        var overview = await admin.GetJsonAsync("/api/v1/lists");

        renamed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        hidden.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var item = Single(items, itemId);
        item.GetProperty("name").GetString().Should().Be($"{name}!");
        item.GetProperty("isBuiltIn").GetBoolean().Should().BeFalse();
        item.GetProperty("isHidden").GetBoolean().Should().BeTrue();
        item.GetProperty("usageCount").GetInt32().Should().Be(0);
        Single(options, itemId).GetProperty("isHidden").GetBoolean().Should().BeTrue();
        overview.EnumerateArray().Select(list => list.GetProperty("list").GetString())
            .Should().Equal(
                nameof(SchoolList.LeadSources), nameof(SchoolList.LostReasons), nameof(SchoolList.DrivingSkills),
                nameof(SchoolList.VehiclePapers), nameof(SchoolList.VehicleWorks), nameof(SchoolList.StaffPapers));

        var order = Ids(items).ToList();
        var reversed = Enumerable.Reverse(order).ToList();
        using var reordered = await admin.SendJsonAsync(HttpMethod.Put, "/api/v1/lists/LostReasons/order", new { ItemIds = reversed });
        var afterReorder = await admin.GetJsonAsync("/api/v1/lists/LostReasons");
        using var restored = await admin.SendJsonAsync(HttpMethod.Put, "/api/v1/lists/LostReasons/order", new { ItemIds = order });
        using var deleted = await admin.SendJsonAsync(HttpMethod.Delete, $"/api/v1/lists/LostReasons/items/{itemId}");
        var afterDelete = await admin.GetJsonAsync("/api/v1/lists/LostReasons");

        reordered.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Ids(afterReorder).Should().Equal(reversed);
        restored.StatusCode.Should().Be(HttpStatusCode.NoContent);
        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Ids(afterDelete).Should().Equal(order.Where(id => id != itemId));
    }

    [Fact]
    public async Task Administrator_CannotDeleteASystemItemOrAnItemInUse()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var sourceId = await admin.CreateAsync("/api/v1/lists/LeadSources/items", new { Name = $"Ярмарка {Guid.NewGuid():N}"[..20] });
        await admin.CreateAsync("/api/v1/leads", new { ContactName = "Нина Ярмаркина", Phone = "+79990004455", SourceId = sourceId });

        using var system = await admin.SendJsonAsync(
            HttpMethod.Delete, $"/api/v1/lists/LeadSources/items/{BuiltInListItems.Website.Id}");
        using var inUse = await admin.SendJsonAsync(HttpMethod.Delete, $"/api/v1/lists/LeadSources/items/{sourceId}");
        using var hidden = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/lists/LeadSources/items/{sourceId}/hide");
        using var refusedLead = await admin.SendJsonAsync(
            HttpMethod.Post, "/api/v1/leads", new { ContactName = "Олег Поздний", Phone = "+79990004466", SourceId = sourceId });

        (await system.ReadJsonAsync()).GetProperty("code").GetString().Should().Be("ListItem.SystemItem");
        inUse.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await inUse.ReadJsonAsync()).GetProperty("code").GetString().Should().Be("Lists.ItemInUse");
        hidden.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await refusedLead.ReadJsonAsync()).GetProperty("code").GetString().Should().Be("Lead.SourceHidden");
    }

    [Fact]
    public async Task Manager_ChoosesFromTheListButCannotChangeIt()
    {
        using var manager = await api.SignedInClientAsync(UserRole.Manager);

        var options = await manager.GetJsonAsync("/api/v1/lists/LeadSources/options");
        using var added = await manager.SendJsonAsync(HttpMethod.Post, "/api/v1/lists/LeadSources/items", new { Name = "Своё" });
        using var read = await manager.GetAsync("/api/v1/lists/LeadSources", TestContext.Current.CancellationToken);

        Ids(options).Should().Contain(BuiltInListItems.Website.Id);
        Single(options, BuiltInListItems.Website.Id).GetProperty("name").GetString().Should().NotBeNullOrWhiteSpace();
        added.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        read.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
