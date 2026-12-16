namespace AutoElite.Application.Lists;

/// <summary>Loads an item of a list for a command, reporting an item of another list as not found.</summary>
internal static class ListItemLookup
{
    /// <summary>Loads an item and checks that it belongs to the list.</summary>
    /// <param name="repository">The repository of the items.</param>
    /// <param name="list">The list named by the request.</param>
    /// <param name="itemId">The identifier of the item.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The item, or a not-found failure.</returns>
    public static async Task<Result<ListItem>> LoadAsync(
        this IListItemRepository repository, SchoolList list, Guid itemId, CancellationToken cancellationToken)
    {
        var item = await repository.GetByIdAsync(itemId, cancellationToken);

        return item is not null && item.List == list ? item : Result.Failure<ListItem>(ApplicationErrors.NotFound<ListItem>());
    }
}
