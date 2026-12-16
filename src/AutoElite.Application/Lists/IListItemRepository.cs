namespace AutoElite.Application.Lists;

/// <summary>Loads, adds and removes the items of the school's lists for commands.</summary>
public interface IListItemRepository : IRepository<ListItem>
{
    /// <summary>Loads every item of a list, hidden ones included, in their order.</summary>
    /// <param name="list">The list.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<ListItem>> GetListAsync(SchoolList list, CancellationToken cancellationToken = default);

    /// <summary>Counts the records that refer to an item, such as the leads that arrived through a source.</summary>
    /// <param name="item">The item.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<int> CountUsesAsync(ListItem item, CancellationToken cancellationToken = default);

    /// <summary>Removes an item; it is deleted on the next save.</summary>
    /// <param name="item">The item to remove.</param>
    void Remove(ListItem item);
}
