using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Places;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>Returns seeded places and records the list arguments; filtering is the infrastructure's job.</summary>
internal sealed class FakePlaceQueries : IPlaceQueries
{
    private readonly Dictionary<Guid, PlaceItem> _places = [];

    public (Guid? BranchId, bool? IsActive, DataScope Scope)? LastListCall { get; private set; }

    public void Seed(PlaceItem place) => _places.Add(place.Id, place);

    public Task<IReadOnlyList<PlaceItem>> GetListAsync(
        Guid? branchId, bool? isActive, DataScope scope, CancellationToken cancellationToken = default)
    {
        LastListCall = (branchId, isActive, scope);

        return Task.FromResult<IReadOnlyList<PlaceItem>>([.. _places.Values]);
    }

    public Task<PlaceItem?> GetAsync(Guid placeId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_places.GetValueOrDefault(placeId));
}
