using System.Globalization;

namespace AutoElite.Application.Lists.GetListItems;

/// <summary>Names the items in the reader's language.</summary>
internal sealed class GetListItemsQueryHandler(IListItemQueries listQueries)
    : IQueryHandler<GetListItemsQuery, IReadOnlyList<ListItemDetails>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ListItemDetails>>> Handle(GetListItemsQuery query, CancellationToken cancellationToken)
    {
        var culture = CultureInfo.CurrentUICulture;
        var items = await listQueries.GetItemsAsync(query.List, cancellationToken);

        return items.Select(usage => Details(usage, culture)).ToList();
    }

    private static ListItemDetails Details(ListItemUsage usage, CultureInfo culture)
    {
        var item = usage.Item;
        var defaultName = item.IsBuiltIn ? new ListItemName(item.List, item.Code, null).In(culture) : null;

        return new ListItemDetails(
            item.Id, ListItemName.Of(item).In(culture), defaultName, item.IsBuiltIn, item.IsSystem, item.IsHidden, usage.UsageCount);
    }
}
