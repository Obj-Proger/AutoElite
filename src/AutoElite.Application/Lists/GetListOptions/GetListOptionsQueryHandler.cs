using System.Globalization;

namespace AutoElite.Application.Lists.GetListOptions;

/// <summary>Names the items in the reader's language, in the order of the list.</summary>
internal sealed class GetListOptionsQueryHandler(IListItemQueries listQueries)
    : IQueryHandler<GetListOptionsQuery, IReadOnlyList<ListItemOption>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ListItemOption>>> Handle(GetListOptionsQuery query, CancellationToken cancellationToken)
    {
        var culture = CultureInfo.CurrentUICulture;
        var items = await listQueries.GetItemsAsync(query.List, cancellationToken);

        return items
            .Select(usage => new ListItemOption(usage.Item.Id, ListItemName.Of(usage.Item).In(culture), usage.Item.IsHidden))
            .ToList();
    }
}
