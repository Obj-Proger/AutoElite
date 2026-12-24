namespace AutoElite.Application.Places;

/// <summary>Reads places for queries.</summary>
public interface IPlaceQueries
{
    /// <summary>
    /// Reads the places inside the scope, sorted by name. A school has few places, so the list is not paged.
    /// </summary>
    /// <param name="branchId">Only places of this branch; <see langword="null"/> for all.</param>
    /// <param name="isActive">Only places in use or only those no longer used; <see langword="null"/> for all.</param>
    /// <param name="scope">The branches the caller may see; shared places are in every scope.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<PlaceItem>> GetListAsync(
        Guid? branchId, bool? isActive, DataScope scope, CancellationToken cancellationToken = default);

    /// <summary>Reads one place.</summary>
    /// <param name="placeId">The identifier of the place.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The place, or <see langword="null"/> if it does not exist.</returns>
    Task<PlaceItem?> GetAsync(Guid placeId, CancellationToken cancellationToken = default);
}
