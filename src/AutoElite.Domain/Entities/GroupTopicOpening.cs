namespace AutoElite.Domain.Entities;

/// <summary>
/// A topic whose materials the instructor opened to the students of a group before the school's rules would. Part of the
/// group aggregate.
/// </summary>
public sealed class GroupTopicOpening : BaseEntity
{
    /// <summary>Gets the topic of the course.</summary>
    public Guid TopicId { get; private set; }

    /// <summary>Gets who opened the topic.</summary>
    public Guid OpenedByUserId { get; private set; }

    /// <summary>Gets when the topic was opened, in UTC.</summary>
    public DateTime OpenedAtUtc { get; private set; }

    private GroupTopicOpening(Guid id, Guid topicId, Guid openedByUserId, DateTime openedAtUtc) : base(id)
    {
        TopicId = topicId;
        OpenedByUserId = openedByUserId;
        OpenedAtUtc = openedAtUtc;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private GroupTopicOpening()
    {
    }

    /// <summary>Records an opening.</summary>
    internal static GroupTopicOpening Create(Guid topicId, Guid openedByUserId, DateTime utcNow) =>
        new(Guid.CreateVersion7(), topicId, openedByUserId, utcNow);
}
