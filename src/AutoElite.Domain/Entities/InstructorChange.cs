namespace AutoElite.Domain.Entities;

/// <summary>A change of a student's own driving instructor. Part of the practice profile aggregate.</summary>
public sealed class InstructorChange : BaseEntity
{
    /// <summary>Gets the instructor the student got, or <see langword="null"/> when the student was left without one.</summary>
    public Guid? InstructorId { get; private set; }

    /// <summary>Gets who made the change.</summary>
    public Guid ChangedByUserId { get; private set; }

    /// <summary>Gets when the change was made, in UTC.</summary>
    public DateTime ChangedAtUtc { get; private set; }

    /// <summary>Gets why the change was made, if given.</summary>
    public string? Reason { get; private set; }

    private InstructorChange(Guid id, Guid? instructorId, Guid changedByUserId, DateTime changedAtUtc, string? reason) : base(id)
    {
        InstructorId = instructorId;
        ChangedByUserId = changedByUserId;
        ChangedAtUtc = changedAtUtc;
        Reason = reason;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private InstructorChange()
    {
    }

    /// <summary>Records a change.</summary>
    internal static InstructorChange Create(Guid? instructorId, Guid changedByUserId, DateTime utcNow, string? reason) =>
        new(Guid.CreateVersion7(), instructorId, changedByUserId, utcNow, reason);
}
