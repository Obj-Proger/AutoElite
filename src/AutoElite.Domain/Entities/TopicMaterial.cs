using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A study material of a course topic: a file, a link, a video by its link or an article. The students of a group see it
/// as the school's rules and the instructor of the group allow.
/// </summary>
public sealed class TopicMaterial : AuditableEntity
{
    /// <summary>The longest title of a material.</summary>
    public const int MaxTitleLength = 200;

    /// <summary>The longest link.</summary>
    public const int MaxUrlLength = 2000;

    /// <summary>The longest article, in characters.</summary>
    public const int MaxBodyLength = 100_000;

    /// <summary>The longest time a material may say it takes, in minutes.</summary>
    public const int MaxMinutes = 600;

    /// <summary>Gets the course of the topic.</summary>
    public Guid CourseId { get; private set; }

    /// <summary>Gets the topic.</summary>
    public Guid TopicId { get; private set; }

    /// <summary>Gets the kind of the material.</summary>
    public MaterialKind Kind { get; private set; }

    /// <summary>Gets the title of the material.</summary>
    public string Title { get; private set; } = null!;

    /// <summary>Gets the link of a link or a video.</summary>
    public string? Url { get; private set; }

    /// <summary>Gets the text of an article, in simple formatted text: headings, lists, bold and links.</summary>
    public string? Body { get; private set; }

    /// <summary>Gets the document of a file, attached to the topic.</summary>
    public Guid? DocumentId { get; private set; }

    /// <summary>Gets how many minutes the material takes, if given.</summary>
    public int? Minutes { get; private set; }

    /// <summary>Gets the one-based position of the material in its topic; the students see the materials in this order.</summary>
    public int Position { get; private set; }

    private TopicMaterial(Guid id, Course course, Guid topicId, MaterialKind kind) : base(id)
    {
        CourseId = course.Id;
        TopicId = topicId;
        Kind = kind;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private TopicMaterial()
    {
    }

    /// <summary>Adds a material at a position of a topic.</summary>
    /// <param name="course">The course of the topic.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="kind">The kind of the material, which does not change.</param>
    /// <param name="content">What the material holds.</param>
    /// <param name="position">The one-based position among the materials of the topic.</param>
    /// <returns>The material, or the first validation failure.</returns>
    public static Result<TopicMaterial> Create(Course course, Guid topicId, MaterialKind kind, MaterialContent content, int position)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(content);

        if (!course.Topics.Any(topic => topic.Id == topicId))
            return Result.Failure<TopicMaterial>(DomainErrors.Course.TopicNotFound);

        var kindResult = Guard.DefinedEnum(kind, DomainErrors.TopicMaterial.KindNotDefined);
        if (kindResult.IsFailure)
            return Result.Failure<TopicMaterial>(kindResult.Error);

        var material = new TopicMaterial(Guid.CreateVersion7(), course, topicId, kind) { Position = Math.Max(1, position) };
        var result = material.Update(content);

        return result.IsSuccess ? material : Result.Failure<TopicMaterial>(result.Error);
    }

    /// <summary>Changes what the material holds; its kind stays.</summary>
    /// <param name="content">What the material holds.</param>
    /// <returns>A failure if the content does not suit the kind.</returns>
    public Result Update(MaterialContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var titleResult = Guard.RequiredText(
            content.Title, MaxTitleLength, DomainErrors.TopicMaterial.TitleEmpty, DomainErrors.TopicMaterial.TitleTooLong);
        if (titleResult.IsFailure)
            return Result.Failure(titleResult.Error);

        if (content.Minutes is < 1 or > MaxMinutes)
            return Result.Failure(DomainErrors.TopicMaterial.MinutesOutOfRange);

        string? url = null;
        string? body = null;
        Guid? documentId = null;
        switch (Kind)
        {
            case MaterialKind.File:
                if (content.DocumentId is not { } document || document == Guid.Empty)
                    return Result.Failure(DomainErrors.TopicMaterial.DocumentRequired);

                documentId = document;
                break;
            case MaterialKind.Link or MaterialKind.Video:
                var urlResult = ValidateUrl(content.Url);
                if (urlResult.IsFailure)
                    return Result.Failure(urlResult.Error);

                url = urlResult.Value;
                break;
            default:
                var bodyResult = Guard.RequiredText(
                    content.Body, MaxBodyLength, DomainErrors.TopicMaterial.BodyEmpty, DomainErrors.TopicMaterial.BodyTooLong);
                if (bodyResult.IsFailure)
                    return Result.Failure(bodyResult.Error);

                body = bodyResult.Value;
                break;
        }

        Title = titleResult.Value;
        Url = url;
        Body = body;
        DocumentId = documentId;
        Minutes = content.Minutes;

        return Result.Success();
    }

    /// <summary>Moves the material to a position of its topic; the application renumbers the others.</summary>
    /// <param name="position">The one-based position.</param>
    public void MoveTo(int position) => Position = Math.Max(1, position);

    private static Result<string> ValidateUrl(string? value)
    {
        var textResult = Guard.RequiredText(value, MaxUrlLength, DomainErrors.TopicMaterial.UrlNotValid, DomainErrors.TopicMaterial.UrlNotValid);
        if (textResult.IsFailure)
            return textResult;

        return Uri.TryCreate(textResult.Value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? textResult
            : Result.Failure<string>(DomainErrors.TopicMaterial.UrlNotValid);
    }
}

/// <summary>What a study material holds; the kind of the material says which values count.</summary>
/// <param name="Title">The title of the material.</param>
/// <param name="Url">The link of a link or a video.</param>
/// <param name="Body">The text of an article.</param>
/// <param name="DocumentId">The document of a file, attached to the topic.</param>
/// <param name="Minutes">How many minutes the material takes, if given.</param>
public sealed record MaterialContent(string? Title, string? Url = null, string? Body = null, Guid? DocumentId = null, int? Minutes = null);
