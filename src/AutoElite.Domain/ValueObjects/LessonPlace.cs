using AutoElite.Domain.Entities;

namespace AutoElite.Domain.ValueObjects;

/// <summary>
/// Where a driving lesson starts: a place of the school's catalogue, a place in the instructor's own words, or not
/// agreed yet.
/// </summary>
/// <param name="PlaceId">The place of the catalogue, if chosen.</param>
/// <param name="Text">The place in the instructor's own words, if it is not in the catalogue.</param>
public sealed record LessonPlace(Guid? PlaceId, string? Text)
{
    /// <summary>The longest place in the instructor's own words.</summary>
    public const int MaxTextLength = 300;

    /// <summary>Gets the place that is not agreed yet.</summary>
    public static LessonPlace Unknown { get; } = new(null, null);

    /// <summary>Chooses a place.</summary>
    /// <param name="place">The place of the catalogue, if chosen; it must be active. It wins over the text.</param>
    /// <param name="text">The place in own words, if it is not in the catalogue.</param>
    /// <returns>The place, or a failure if it is not in use or the text is too long.</returns>
    public static Result<LessonPlace> Create(Place? place, string? text)
    {
        if (place is { IsActive: false })
            return Result.Failure<LessonPlace>(DomainErrors.DrivingSlot.PlaceInactive);

        if (place is not null)
            return new LessonPlace(place.Id, null);

        var textResult = Guard.OptionalText(text, MaxTextLength, DomainErrors.DrivingSlot.PlaceTextTooLong);

        return textResult.IsFailure
            ? Result.Failure<LessonPlace>(textResult.Error)
            : new LessonPlace(null, textResult.Value);
    }
}
