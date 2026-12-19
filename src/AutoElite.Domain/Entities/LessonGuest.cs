namespace AutoElite.Domain.Entities;

/// <summary>
/// A student of another group who comes to a theory lesson to make up its topics. Their presence counts for them the same
/// way as at a lesson of their own group. Part of the lesson aggregate.
/// </summary>
public sealed class LessonGuest : BaseEntity
{
    /// <summary>Gets the contract of the student.</summary>
    public Guid ContractId { get; private set; }

    /// <summary>Gets the student.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Gets the user who added the guest: the student themselves or a member of the staff.</summary>
    public Guid AddedByUserId { get; private set; }

    /// <summary>Gets when the guest was added, in UTC.</summary>
    public DateTime AddedAtUtc { get; private set; }

    private LessonGuest(Guid id, Guid contractId, Guid studentId, Guid addedByUserId, DateTime addedAtUtc) : base(id)
    {
        ContractId = contractId;
        StudentId = studentId;
        AddedByUserId = addedByUserId;
        AddedAtUtc = addedAtUtc;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private LessonGuest()
    {
    }

    /// <summary>Creates a guest.</summary>
    internal static LessonGuest Create(Guid contractId, Guid studentId, Guid addedByUserId, DateTime utcNow) =>
        new(Guid.CreateVersion7(), contractId, studentId, addedByUserId, utcNow);
}
