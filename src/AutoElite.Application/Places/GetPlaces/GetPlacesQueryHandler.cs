namespace AutoElite.Application.Places.GetPlaces;

/// <summary>Reads the places within the caller's scope; a branch outside the scope gives an empty list.</summary>
internal sealed class GetPlacesQueryHandler(IPlaceQueries placeQueries, ICurrentUser currentUser)
    : IQueryHandler<GetPlacesQuery, IReadOnlyList<PlaceItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<PlaceItem>>> Handle(GetPlacesQuery query, CancellationToken cancellationToken)
    {
        var scope = DataScope.For(currentUser);
        if (query.BranchId is { } branchId && !scope.Includes(branchId))
            return Result.Success<IReadOnlyList<PlaceItem>>([]);

        return Result.Success(await placeQueries.GetListAsync(query.BranchId, query.IsActive, scope, cancellationToken));
    }
}
