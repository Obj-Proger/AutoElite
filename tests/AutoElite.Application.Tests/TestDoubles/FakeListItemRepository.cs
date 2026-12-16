using AutoElite.Application.Lists;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>Holds the built-in items, as the migration creates them, and counts uses from <see cref="Uses"/>.</summary>
internal sealed class FakeListItemRepository : InMemoryRepository<ListItem>, IListItemRepository, IListItemQueries
{
    public FakeListItemRepository()
    {
        foreach (var builtIn in BuiltInListItems.All)
            Seed(ListItem.FromBuiltIn(builtIn));
    }

    /// <summary>Gets the number of records that refer to each item.</summary>
    public Dictionary<Guid, int> Uses { get; } = [];

    /// <summary>Gets the item of a built-in definition.</summary>
    public ListItem Of(BuiltInListItem builtIn) => Items.Single(item => item.Id == builtIn.Id);

    public Task<IReadOnlyList<ListItem>> GetListAsync(SchoolList list, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ListItem>>([.. Items.Where(item => item.List == list).OrderBy(item => item.SortOrder)]);

    public Task<int> CountUsesAsync(ListItem item, CancellationToken cancellationToken = default) =>
        Task.FromResult(Uses.GetValueOrDefault(item.Id));

    public async Task<IReadOnlyList<ListItemUsage>> GetItemsAsync(SchoolList list, CancellationToken cancellationToken = default) =>
        [.. (await GetListAsync(list, cancellationToken)).Select(item => new ListItemUsage(item, Uses.GetValueOrDefault(item.Id)))];
}
