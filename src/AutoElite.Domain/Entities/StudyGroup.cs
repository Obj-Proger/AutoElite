using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A study group: students of one course who attend theory lessons together under a responsible theory instructor.
/// Students join through their contracts; the group keeps the full history of enrollments.
/// </summary>
/// <remarks>
/// <para>
/// The capacity is checked against the current members. Two concurrent enrollments could both pass that check, so
/// the persistence layer must treat a change of the enrollments as a change of the group (one concurrency token for
/// the aggregate).
/// </para>
/// <para>
/// A deactivated group (training finished or cancelled) cannot be modified and accepts no new students, but a
/// student can still be withdrawn, so that closing a contract always succeeds.
/// </para>
/// </remarks>
public sealed class StudyGroup : AuditableEntity
{
    /// <summary>The largest number of students a group may hold.</summary>
    public const int MaxCapacity = 100;

    /// <summary>The longest group name.</summary>
    public const int MaxNameLength = 200;

    private readonly List<GroupEnrollment> _enrollments = [];

    private readonly List<GroupTopicOpening> _openedTopics = [];

    /// <summary>Gets the group name.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Gets the identifier of the course the group studies.</summary>
    public Guid CourseId { get; private set; }

    /// <summary>Gets the licence category of the course, copied when the group was formed.</summary>
    public LicenseCategory Category { get; private set; }

    /// <summary>Gets the identifier of the responsible theory instructor.</summary>
    public Guid TheoryInstructorId { get; private set; }

    /// <summary>Gets the identifier of the branch, or <see langword="null"/> if the group is not tied to one.</summary>
    public Guid? BranchId { get; private set; }

    /// <summary>Gets the first day of training.</summary>
    public DateOnly StartDate { get; private set; }

    /// <summary>Gets the planned last day of training.</summary>
    public DateOnly EndDate { get; private set; }

    /// <summary>Gets the maximum number of current members.</summary>
    public int Capacity { get; private set; }

    /// <summary>Gets a value indicating whether the group is active.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Gets all enrollments, current and withdrawn, in the order they were made.</summary>
    public IReadOnlyList<GroupEnrollment> Enrollments => _enrollments.AsReadOnly();

    /// <summary>Gets how the group learns the theory.</summary>
    public GroupFormat Format { get; private set; } = GroupFormat.InPerson;

    /// <summary>Gets the lasting link of the video call of the group's online lessons, if any.</summary>
    public string? VideoLink { get; private set; }

    /// <summary>Gets how the group meets, once its schedule was laid out by it.</summary>
    public GroupScheduleTemplate? Template { get; private set; }

    /// <summary>Gets the topics whose materials the instructor opened to the students early.</summary>
    public IReadOnlyList<GroupTopicOpening> OpenedTopics => _openedTopics.AsReadOnly();

    /// <summary>Gets the number of current members.</summary>
    public int CurrentMemberCount => _enrollments.Count(enrollment => enrollment.IsCurrent);

    private StudyGroup(Guid id, Course course, Guid? branchId, GroupDetails details) : base(id)
    {
        CourseId = course.Id;
        Category = course.Category;
        BranchId = branchId;
        Apply(details);
        IsActive = true;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private StudyGroup()
    {
    }

    /// <summary>Forms a new active group without members.</summary>
    /// <param name="name">The group name. Required.</param>
    /// <param name="course">The course; it must be active. Its identifier and category are copied.</param>
    /// <param name="theoryInstructorId">The responsible theory instructor; checking the role is up to the caller.</param>
    /// <param name="branchId">The branch, if any.</param>
    /// <param name="startDate">The first day of training.</param>
    /// <param name="endDate">The planned last day of training; must be later than the start.</param>
    /// <param name="capacity">The maximum number of students, from 1 to <see cref="MaxCapacity"/>.</param>
    /// <returns>The created group, or the first validation failure encountered.</returns>
    public static Result<StudyGroup> Create(
        string? name, Course course, Guid theoryInstructorId, Guid? branchId, DateOnly startDate, DateOnly endDate, int capacity)
    {
        if (!course.IsActive)
            return Result.Failure<StudyGroup>(DomainErrors.StudyGroup.CourseInactive);

        var detailsResult = ValidateDetails(name, theoryInstructorId, startDate, endDate, capacity, currentMemberCount: 0);
        if (detailsResult.IsFailure)
            return Result.Failure<StudyGroup>(detailsResult.Error);

        if (branchId is { } branch && branch == Guid.Empty)
            return Result.Failure<StudyGroup>(DomainErrors.StudyGroup.BranchIdEmpty);

        return new StudyGroup(Guid.CreateVersion7(), course, branchId, detailsResult.Value);
    }

    /// <summary>Changes the group details. The capacity cannot drop below the current number of members.</summary>
    /// <returns>A failure if the group is inactive, or the first validation failure encountered.</returns>
    public Result UpdateDetails(string? name, Guid theoryInstructorId, DateOnly startDate, DateOnly endDate, int capacity)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.StudyGroup.CannotModifyInactive);

        var detailsResult = ValidateDetails(name, theoryInstructorId, startDate, endDate, capacity, CurrentMemberCount);
        if (detailsResult.IsFailure)
            return Result.Failure(detailsResult.Error);

        Apply(detailsResult.Value);

        return Result.Success();
    }

    /// <summary>Enrolls the student of a contract and raises <see cref="StudentEnrolledDomainEvent"/>.</summary>
    /// <param name="contract">The contract; it must be active and for the group's course.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>
    /// The enrollment, or a failure if the group is inactive or full, the contract is not active or is for another
    /// course, or the contract is already a current member.
    /// </returns>
    public Result<GroupEnrollment> Enroll(Contract contract, DateTime utcNow) => Enroll(contract, utcNow, transferredFromGroupId: null);

    /// <summary>Adds a student to the group, as <see cref="Enroll(Contract, DateTime)"/>, possibly moved from another group.</summary>
    /// <param name="contract">The student's contract; it must be active and on the group's course.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="transferredFromGroupId">The group the student was moved from, if any.</param>
    /// <returns>The new enrollment, or the first validation failure.</returns>
    public Result<GroupEnrollment> Enroll(Contract contract, DateTime utcNow, Guid? transferredFromGroupId)
    {
        if (!IsActive)
            return Result.Failure<GroupEnrollment>(DomainErrors.StudyGroup.CannotModifyInactive);

        if (contract.Status != ContractStatus.Active)
            return Result.Failure<GroupEnrollment>(DomainErrors.StudyGroup.ContractNotActive);

        if (contract.CourseId != CourseId)
            return Result.Failure<GroupEnrollment>(DomainErrors.StudyGroup.CourseMismatch);

        if (FindCurrentEnrollment(contract.Id) is not null)
            return Result.Failure<GroupEnrollment>(DomainErrors.StudyGroup.AlreadyEnrolled);

        if (CurrentMemberCount >= Capacity)
            return Result.Failure<GroupEnrollment>(DomainErrors.StudyGroup.GroupFull);

        var enrollment = GroupEnrollment.Create(contract.Id, contract.StudentId, utcNow, transferredFromGroupId);
        _enrollments.Add(enrollment);
        RaiseDomainEvent(new StudentEnrolledDomainEvent(Id, contract.Id, contract.StudentId, utcNow));

        return enrollment;
    }

    /// <summary>
    /// Ends the current enrollment of a contract and raises <see cref="StudentWithdrawnDomainEvent"/>.
    /// Allowed even when the group is inactive.
    /// </summary>
    /// <returns>A failure if the contract is not a current member.</returns>
    public Result Withdraw(Guid contractId, DateTime utcNow)
    {
        var enrollment = FindCurrentEnrollment(contractId);
        if (enrollment is null)
            return Result.Failure(DomainErrors.StudyGroup.NotEnrolled);

        enrollment.Withdraw(utcNow);
        RaiseDomainEvent(new StudentWithdrawnDomainEvent(Id, contractId, enrollment.StudentId, utcNow));

        return Result.Success();
    }

    /// <summary>Sets how the group learns the theory and the link of its video call.</summary>
    /// <param name="format">How the group learns.</param>
    /// <param name="videoLink">The lasting link of the video call, if any.</param>
    /// <returns>A failure if the group is inactive or a value is not valid.</returns>
    public Result SetTheoryFormat(GroupFormat format, string? videoLink)
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.StudyGroup.CannotModifyInactive);

        var formatResult = Guard.DefinedEnum(format, DomainErrors.StudyGroup.FormatNotDefined);
        if (formatResult.IsFailure)
            return Result.Failure(formatResult.Error);

        var linkResult = LessonSetting.ValidateLink(videoLink);
        if (linkResult.IsFailure)
            return Result.Failure(linkResult.Error);

        Format = format;
        VideoLink = linkResult.Value;

        return Result.Success();
    }

    /// <summary>Keeps how the group meets, once its schedule is laid out by it.</summary>
    /// <param name="template">The template.</param>
    /// <returns>A failure if the group is inactive.</returns>
    public Result SetTemplate(GroupScheduleTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);

        if (!IsActive)
            return Result.Failure(DomainErrors.StudyGroup.CannotModifyInactive);

        Template = template;

        return Result.Success();
    }

    /// <summary>Opens the materials of topics to the students of the group before the school's rules would.</summary>
    /// <param name="course">The group's course.</param>
    /// <param name="topicIds">Topics of the course; topics already open are skipped.</param>
    /// <param name="userId">Who opens them.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the course is not the group's or a topic is not the course's.</returns>
    public Result OpenTopics(Course course, IReadOnlyCollection<Guid> topicIds, Guid userId, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(topicIds);

        if (course.Id != CourseId)
            return Result.Failure(DomainErrors.TheoryLesson.CourseMismatch);

        if (topicIds.Any(id => course.Topics.All(topic => topic.Id != id)))
            return Result.Failure(DomainErrors.Course.TopicNotFound);

        foreach (var topicId in topicIds.Distinct().Where(id => !IsOpened(id)))
            _openedTopics.Add(GroupTopicOpening.Create(topicId, userId, utcNow));

        return Result.Success();
    }

    /// <summary>Takes back an early opening of a topic; the school's rules still apply.</summary>
    /// <param name="topicId">The topic.</param>
    /// <returns>A failure if the topic was not opened early.</returns>
    public Result CloseTopic(Guid topicId)
    {
        var opening = _openedTopics.Find(item => item.TopicId == topicId);
        if (opening is null)
            return Result.Failure(DomainErrors.StudyGroup.TopicNotOpened);

        _openedTopics.Remove(opening);

        return Result.Success();
    }

    /// <summary>Tells whether the instructor opened a topic early.</summary>
    /// <param name="topicId">The topic.</param>
    /// <returns><see langword="true"/> if the topic was opened early.</returns>
    public bool IsOpened(Guid topicId) => _openedTopics.Exists(item => item.TopicId == topicId);

    /// <summary>Deactivates the group when training has finished or the group is cancelled.</summary>
    /// <returns>A failure if the group is already inactive.</returns>
    public Result Deactivate()
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.StudyGroup.AlreadyInactive);

        IsActive = false;

        return Result.Success();
    }

    /// <summary>Reactivates a previously deactivated group.</summary>
    /// <returns>A failure if the group is already active.</returns>
    public Result Reactivate()
    {
        if (IsActive)
            return Result.Failure(DomainErrors.StudyGroup.AlreadyActive);

        IsActive = true;

        return Result.Success();
    }

    private GroupEnrollment? FindCurrentEnrollment(Guid contractId) =>
        _enrollments.Find(enrollment => enrollment.IsCurrent && enrollment.ContractId == contractId);

    private void Apply(GroupDetails details)
    {
        Name = details.Name;
        TheoryInstructorId = details.TheoryInstructorId;
        StartDate = details.StartDate;
        EndDate = details.EndDate;
        Capacity = details.Capacity;
    }

    private static Result<GroupDetails> ValidateDetails(
        string? name, Guid theoryInstructorId, DateOnly startDate, DateOnly endDate, int capacity, int currentMemberCount)
    {
        var nameResult = Guard.RequiredText(name, MaxNameLength, DomainErrors.StudyGroup.NameEmpty, DomainErrors.StudyGroup.NameTooLong);
        if (nameResult.IsFailure)
            return Result.Failure<GroupDetails>(nameResult.Error);

        var instructorResult = Guard.NotEmpty(theoryInstructorId, DomainErrors.StudyGroup.InstructorIdEmpty);
        if (instructorResult.IsFailure)
            return Result.Failure<GroupDetails>(instructorResult.Error);

        if (endDate <= startDate)
            return Result.Failure<GroupDetails>(DomainErrors.StudyGroup.EndNotAfterStart);

        if (capacity is < 1 or > MaxCapacity)
            return Result.Failure<GroupDetails>(DomainErrors.StudyGroup.CapacityOutOfRange);

        if (capacity < currentMemberCount)
            return Result.Failure<GroupDetails>(DomainErrors.StudyGroup.CapacityBelowMemberCount);

        return new GroupDetails(nameResult.Value, theoryInstructorId, startDate, endDate, capacity);
    }

    /// <summary>Validated group details, passed between validation and assignment.</summary>
    private sealed record GroupDetails(string Name, Guid TheoryInstructorId, DateOnly StartDate, DateOnly EndDate, int Capacity);
}
