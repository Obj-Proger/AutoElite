using AutoElite.Domain.Enums;

namespace AutoElite.Domain.ValueObjects;

/// <summary>Where a theory lesson is held: in a classroom, or online by a link.</summary>
/// <param name="Format">How the lesson is held.</param>
/// <param name="ClassroomId">The classroom of a lesson in person, if chosen.</param>
/// <param name="VideoLink">The link of the video call of an online lesson, if it is not the group's.</param>
public sealed record LessonSetting(LessonFormat Format, Guid? ClassroomId = null, string? VideoLink = null)
{
    /// <summary>The longest link of a video call.</summary>
    public const int MaxVideoLinkLength = 2000;

    /// <summary>Gets the setting of a lesson in person without a classroom chosen.</summary>
    public static LessonSetting InPerson { get; } = new(LessonFormat.InPerson);

    /// <summary>Checks the setting and tidies the link.</summary>
    /// <returns>The setting with the link trimmed, or a failure if a value is not valid.</returns>
    public Result<LessonSetting> Validate()
    {
        if (!Enum.IsDefined(Format))
            return Result.Failure<LessonSetting>(DomainErrors.TheoryLesson.FormatNotDefined);

        if (ClassroomId == Guid.Empty)
            return Result.Failure<LessonSetting>(DomainErrors.TheoryLesson.ClassroomIdEmpty);

        var linkResult = ValidateLink(VideoLink);
        if (linkResult.IsFailure)
            return Result.Failure<LessonSetting>(linkResult.Error);

        return Format == LessonFormat.Online
            ? this with { ClassroomId = null, VideoLink = linkResult.Value }
            : this with { VideoLink = linkResult.Value };
    }

    /// <summary>Checks the link of a video call.</summary>
    /// <param name="link">The link, or <see langword="null"/> for none.</param>
    /// <returns>The trimmed link or <see langword="null"/>, or a failure if it is not a web address.</returns>
    public static Result<string?> ValidateLink(string? link)
    {
        if (string.IsNullOrWhiteSpace(link))
            return Result.Success<string?>(null);

        var trimmed = link.Trim();

        return trimmed.Length <= MaxVideoLinkLength
               && Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? Result.Success<string?>(trimmed)
            : Result.Failure<string?>(DomainErrors.TheoryLesson.VideoLinkNotValid);
    }
}
