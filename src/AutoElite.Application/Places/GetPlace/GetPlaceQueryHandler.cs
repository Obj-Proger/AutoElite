namespace AutoElite.Application.Places.GetPlace;

/// <summary>Reads the place and hides places outside the caller's scope as not found.</summary>
internal sealed class GetPlaceQueryHandler(IPlaceQueries placeQueries, ICurrentUser currentUser)
    : IQueryHandler<GetPlaceQuery, PlaceItem>
{
    /// <inheritdoc />
    public async Task<Result<PlaceItem>> Handle(GetPlaceQuery query, CancellationToken cancellationToken)
    {
        var place = await placeQueries.GetAsync(query.PlaceId, cancellationToken);

        return place is not null && DataScope.For(currentUser).Includes(place.BranchId)
            ? place
            : Result.Failure<PlaceItem>(ApplicationErrors.NotFound<Place>());
    }
}
