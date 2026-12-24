namespace AutoElite.Application.Places;

/// <summary>Makes the place of a driving lesson from the catalogue or from a text typed by hand.</summary>
internal static class PlaceChecks
{
    /// <summary>
    /// Loads the place, if one was chosen, and makes the place of the lesson. A place outside the caller's scope is
    /// reported as not found.
    /// </summary>
    /// <param name="placeRepository">The place repository.</param>
    /// <param name="placeId">The place of the catalogue, or <see langword="null"/> for none.</param>
    /// <param name="text">A place typed by hand, if any.</param>
    /// <param name="scope">The caller's data scope.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The place of the lesson, or a failure if the place is missing, no longer used, or the text is too long.</returns>
    public static async Task<Result<LessonPlace>> LoadAsync(
        IRepository<Place> placeRepository, Guid? placeId, string? text, DataScope scope, CancellationToken cancellationToken)
    {
        Place? place = null;
        if (placeId is { } id)
        {
            place = await placeRepository.GetByIdAsync(id, cancellationToken);
            if (place is null || !scope.Includes(place.BranchId))
                return Result.Failure<LessonPlace>(ApplicationErrors.NotFound<Place>());
        }

        return LessonPlace.Create(place, text);
    }
}
