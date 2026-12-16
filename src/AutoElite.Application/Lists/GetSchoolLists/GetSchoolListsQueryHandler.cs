namespace AutoElite.Application.Lists.GetSchoolLists;

/// <summary>Counts the items of every list, in the order of <see cref="SchoolList"/>.</summary>
internal sealed class GetSchoolListsQueryHandler(IListItemQueries listQueries)
    : IQueryHandler<GetSchoolListsQuery, IReadOnlyList<SchoolListSummary>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<SchoolListSummary>>> Handle(GetSchoolListsQuery query, CancellationToken cancellationToken)
    {
        var summaries = new List<SchoolListSummary>();
        foreach (var list in Enum.GetValues<SchoolList>())
        {
            var items = await listQueries.GetItemsAsync(list, cancellationToken);
            summaries.Add(new SchoolListSummary(
                list,
                items.Count(usage => !usage.Item.IsHidden),
                items.Count(usage => usage.Item.IsHidden),
                items.Count(usage => !usage.Item.IsBuiltIn)));
        }

        return summaries;
    }
}
