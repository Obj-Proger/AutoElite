namespace AutoElite.Application.Lists;

/// <summary>Reads the school's lists for display.</summary>
public interface IListItemQueries
{
    /// <summary>Reads every item of a list, hidden ones included, in their order, with how many records use each.</summary>
    /// <param name="list">The list.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<ListItemUsage>> GetItemsAsync(SchoolList list, CancellationToken cancellationToken = default);
}

/// <summary>An item of a list and how many records use it.</summary>
/// <param name="Item">The item.</param>
/// <param name="UsageCount">The records that refer to it.</param>
public sealed record ListItemUsage(ListItem Item, int UsageCount);
