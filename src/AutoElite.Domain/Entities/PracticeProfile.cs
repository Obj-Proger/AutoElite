using AutoElite.Domain.Events;

namespace AutoElite.Domain.Entities;

/// <summary>
/// The driving practice of a student by a contract: who their own instructor is, with the history of the changes, and
/// which skill grades the student may see. It is not a term of the contract, so it is kept apart from it.
/// </summary>
/// <remarks>There is at most one profile per contract, which a unique index keeps.</remarks>
public sealed class PracticeProfile : AuditableEntity
{
    /// <summary>The longest reason of a change.</summary>
    public const int MaxReasonLength = 500;

    private readonly List<InstructorChange> _instructorChanges = [];

    // Not read-only, so that the persistence layer can load the stored values into it.
    private List<Guid> _openSkillIds = [];

    /// <summary>Gets the identifier of the contract.</summary>
    public Guid ContractId { get; private set; }

    /// <summary>Gets the identifier of the student, copied from the contract.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Gets the student's own instructor, or <see langword="null"/> until one is chosen.</summary>
    public Guid? InstructorId { get; private set; }

    /// <summary>Gets the changes of the own instructor, in order.</summary>
    public IReadOnlyList<InstructorChange> InstructorChanges => _instructorChanges.AsReadOnly();

    /// <summary>Gets the skills whose grades the student sees; none until the instructor opens them.</summary>
    public IReadOnlyList<Guid> OpenSkillIds => _openSkillIds.AsReadOnly();

    private PracticeProfile(Guid id, Guid contractId, Guid studentId) : base(id)
    {
        ContractId = contractId;
        StudentId = studentId;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private PracticeProfile()
    {
    }

    /// <summary>Starts the profile of a contract, without an own instructor and with every grade closed.</summary>
    /// <param name="contract">The contract.</param>
    /// <returns>The profile.</returns>
    public static PracticeProfile Create(Contract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);

        return new PracticeProfile(Guid.CreateVersion7(), contract.Id, contract.StudentId);
    }

    /// <summary>
    /// Makes an instructor the student's own and raises <see cref="OwnInstructorChangedDomainEvent"/>. The lessons already
    /// booked stay as they are.
    /// </summary>
    /// <param name="instructorId">The instructor; checking the role is up to the caller.</param>
    /// <param name="changedByUserId">Who makes the change.</param>
    /// <param name="reason">Why, if given.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the instructor is the student's own already or an argument is invalid.</returns>
    public Result ChooseInstructor(Guid instructorId, Guid changedByUserId, string? reason, DateTime utcNow)
    {
        if (instructorId == Guid.Empty)
            return Result.Failure(DomainErrors.PracticeProfile.InstructorIdEmpty);

        if (InstructorId == instructorId)
            return Result.Failure(DomainErrors.PracticeProfile.SameInstructor);

        var reasonResult = Guard.OptionalText(reason, MaxReasonLength, DomainErrors.PracticeProfile.ReasonTooLong);

        return reasonResult.IsFailure
            ? Result.Failure(reasonResult.Error)
            : Change(instructorId, changedByUserId, reasonResult.Value, utcNow);
    }

    /// <summary>
    /// Leaves the student without an own instructor, when the instructor cannot teach them, and raises
    /// <see cref="OwnInstructorChangedDomainEvent"/>.
    /// </summary>
    /// <param name="changedByUserId">Who makes the change.</param>
    /// <param name="reason">Why. Required.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if there is no own instructor or no reason.</returns>
    public Result ReleaseInstructor(Guid changedByUserId, string? reason, DateTime utcNow)
    {
        if (InstructorId is null)
            return Result.Failure(DomainErrors.PracticeProfile.NoInstructor);

        var reasonResult = Guard.RequiredText(
            reason, MaxReasonLength, DomainErrors.PracticeProfile.ReasonEmpty, DomainErrors.PracticeProfile.ReasonTooLong);

        return reasonResult.IsFailure
            ? Result.Failure(reasonResult.Error)
            : Change(null, changedByUserId, reasonResult.Value, utcNow);
    }

    /// <summary>Sets which skill grades the student sees.</summary>
    /// <param name="skillIds">The skills to open; every other skill is closed.</param>
    public void OpenSkills(IEnumerable<Guid> skillIds)
    {
        ArgumentNullException.ThrowIfNull(skillIds);

        _openSkillIds = [.. skillIds.Where(id => id != Guid.Empty).Distinct()];
    }

    private Result Change(Guid? instructorId, Guid changedByUserId, string? reason, DateTime utcNow)
    {
        if (changedByUserId == Guid.Empty)
            return Result.Failure(DomainErrors.PracticeProfile.UserIdEmpty);

        var previous = InstructorId;
        InstructorId = instructorId;
        _instructorChanges.Add(InstructorChange.Create(instructorId, changedByUserId, utcNow, reason));
        RaiseDomainEvent(new OwnInstructorChangedDomainEvent(
            ContractId, StudentId, previous, instructorId, changedByUserId, reason, utcNow));

        return Result.Success();
    }
}
