namespace AutoElite.Domain.ValueObjects;

/// <summary>
/// A part of a topic that a theory lesson covers: its academic hours from the first to the last, counted within the topic.
/// For example, hours 2 to 4 of a topic of 6 hours.
/// </summary>
public sealed class LessonTopicPart : ValueObject
{
    /// <summary>Gets the topic of the course.</summary>
    public Guid TopicId { get; private set; }

    /// <summary>Gets the first academic hour of the topic, from one.</summary>
    public int FirstHour { get; private set; }

    /// <summary>Gets the last academic hour of the topic.</summary>
    public int LastHour { get; private set; }

    /// <summary>Gets how many academic hours of the topic the lesson covers.</summary>
    public int Hours => LastHour - FirstHour + 1;

    private LessonTopicPart(Guid topicId, int firstHour, int lastHour)
    {
        TopicId = topicId;
        FirstHour = firstHour;
        LastHour = lastHour;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private LessonTopicPart()
    {
    }

    /// <summary>Creates a part of a topic.</summary>
    /// <param name="topicId">The topic.</param>
    /// <param name="firstHour">The first academic hour of the topic, from one.</param>
    /// <param name="lastHour">The last academic hour, not before the first.</param>
    /// <returns>The part, or a failure if the hours are not valid.</returns>
    public static Result<LessonTopicPart> Create(Guid topicId, int firstHour, int lastHour)
    {
        var topicResult = Guard.NotEmpty(topicId, DomainErrors.TheoryLesson.TopicIdEmpty);
        if (topicResult.IsFailure)
            return Result.Failure<LessonTopicPart>(topicResult.Error);

        if (firstHour < 1 || lastHour < firstHour)
            return Result.Failure<LessonTopicPart>(DomainErrors.TheoryLesson.PartHoursNotValid);

        return new LessonTopicPart(topicId, firstHour, lastHour);
    }

    /// <summary>Tells whether the part covers an academic hour of a topic.</summary>
    /// <param name="topicId">The topic.</param>
    /// <param name="hour">The academic hour of the topic.</param>
    /// <returns><see langword="true"/> if the part covers the hour.</returns>
    public bool Covers(Guid topicId, int hour) => TopicId == topicId && hour >= FirstHour && hour <= LastHour;

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return TopicId;
        yield return FirstHour;
        yield return LastHour;
    }
}
