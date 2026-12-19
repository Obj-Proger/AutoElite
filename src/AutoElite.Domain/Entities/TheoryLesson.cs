using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A theory lesson of a <see cref="StudyGroup"/> on parts of topics of the course, counted in academic hours, with the
/// attendance of its students and of guests from other groups who make up its topics.
/// </summary>
/// <remarks>
/// <para>
/// The lesson becomes <see cref="TheoryLessonStatus.Completed"/> on its own once the attendance of every current
/// member of the group has been marked. Marks can still be corrected afterwards.
/// </para>
/// <para>
/// Marking a student present counts the lesson on the student's contract, and correcting the mark to absent takes
/// it back, in the same call; the caller saves the lesson and the contract in one unit of work. Learning materials
/// are attached as documents owned by the lesson or by the course topic.
/// </para>
/// </remarks>
public sealed class TheoryLesson : AuditableEntity
{
    /// <summary>The longest lesson that can be scheduled.</summary>
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(8);

    /// <summary>The longest reason of a cancellation.</summary>
    public const int MaxCancellationReasonLength = 1000;

    /// <summary>The most academic hours of one lesson.</summary>
    public const int MaxAcademicHours = 10;

    private readonly List<LessonAttendance> _attendance = [];

    private readonly List<LessonGuest> _guests = [];

    private readonly List<LessonTopicPart> _parts = [];

    /// <summary>Gets the identifier of the study group.</summary>
    public Guid GroupId { get; private set; }

    /// <summary>Gets the identifier of the first course topic the lesson covers.</summary>
    public Guid TopicId { get; private set; }

    /// <summary>Gets the parts of topics the lesson covers, in order.</summary>
    public IReadOnlyList<LessonTopicPart> Parts => _parts.AsReadOnly();

    /// <summary>Gets the academic hours of the lesson: the hours of its parts together.</summary>
    public int AcademicHours { get; private set; }

    /// <summary>Gets how the lesson is held.</summary>
    public LessonFormat Format { get; private set; } = LessonFormat.InPerson;

    /// <summary>Gets the classroom of a lesson in person, if chosen.</summary>
    public Guid? ClassroomId { get; private set; }

    /// <summary>Gets the link of the video call of an online lesson, if it is not the group's.</summary>
    public string? VideoLink { get; private set; }

    /// <summary>Gets the setting of the lesson.</summary>
    public LessonSetting Setting => new(Format, ClassroomId, VideoLink);

    /// <summary>Gets the students of other groups who come to make up the topics of the lesson.</summary>
    public IReadOnlyList<LessonGuest> Guests => _guests.AsReadOnly();

    /// <summary>Gets the identifier of the theory instructor giving the lesson.</summary>
    public Guid InstructorId { get; private set; }

    /// <summary>Gets when the lesson takes place.</summary>
    public TimeInterval Time { get; private set; } = null!;

    /// <summary>Gets the lesson status.</summary>
    public TheoryLessonStatus Status { get; private set; }

    /// <summary>Gets the reason the lesson was cancelled, or <see langword="null"/> if it was not.</summary>
    public string? CancellationReason { get; private set; }

    /// <summary>Gets the attendance marks, one per student, in the order they were first made.</summary>
    public IReadOnlyList<LessonAttendance> Attendance => _attendance.AsReadOnly();

    private TheoryLesson(
        Guid id, StudyGroup group, IReadOnlyList<LessonTopicPart> parts, Guid instructorId, TimeInterval time, LessonSetting setting)
        : base(id)
    {
        GroupId = group.Id;
        InstructorId = instructorId;
        Time = time;
        Status = TheoryLessonStatus.Scheduled;
        ApplyParts(parts);
        ApplySetting(setting);
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private TheoryLesson()
    {
    }

    /// <summary>Schedules a lesson in person on the first academic hour of one topic of the course.</summary>
    /// <param name="group">The study group; it must be active.</param>
    /// <param name="course">The group's course, used to check the topic.</param>
    /// <param name="topicId">A topic of the course.</param>
    /// <param name="instructorId">The theory instructor giving the lesson; checking the role is up to the caller.</param>
    /// <param name="time">When the lesson takes place; it must start in the future and last at most <see cref="MaxDuration"/>.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The scheduled lesson, or the first validation failure encountered.</returns>
    public static Result<TheoryLesson> Schedule(
        StudyGroup group, Course course, Guid topicId, Guid instructorId, TimeInterval time, DateTime utcNow)
    {
        var partResult = LessonTopicPart.Create(topicId, 1, 1);
        if (partResult.IsFailure)
            return Result.Failure<TheoryLesson>(partResult.Error);

        return Schedule(group, course, [partResult.Value], instructorId, time, LessonSetting.InPerson, utcNow);
    }

    /// <summary>Schedules a lesson for a group.</summary>
    /// <param name="group">The study group; it must be active.</param>
    /// <param name="course">The group's course, used to check the topics.</param>
    /// <param name="parts">The parts of topics of the course the lesson covers, in order.</param>
    /// <param name="instructorId">The theory instructor giving the lesson; checking the role is up to the caller.</param>
    /// <param name="time">When the lesson takes place; it must start in the future and last at most <see cref="MaxDuration"/>.</param>
    /// <param name="setting">Where the lesson is held; the caller checks that the classroom is free.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The scheduled lesson, or the first validation failure encountered.</returns>
    public static Result<TheoryLesson> Schedule(
        StudyGroup group,
        Course course,
        IReadOnlyList<LessonTopicPart> parts,
        Guid instructorId,
        TimeInterval time,
        LessonSetting setting,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(setting);

        if (!group.IsActive)
            return Result.Failure<TheoryLesson>(DomainErrors.TheoryLesson.GroupInactive);

        if (course.Id != group.CourseId)
            return Result.Failure<TheoryLesson>(DomainErrors.TheoryLesson.CourseMismatch);

        var partsResult = ValidateParts(course, parts);
        if (partsResult.IsFailure)
            return Result.Failure<TheoryLesson>(partsResult.Error);

        var instructorResult = Guard.NotEmpty(instructorId, DomainErrors.TheoryLesson.InstructorIdEmpty);
        if (instructorResult.IsFailure)
            return Result.Failure<TheoryLesson>(instructorResult.Error);

        var timeResult = ValidateTime(time, utcNow);
        if (timeResult.IsFailure)
            return Result.Failure<TheoryLesson>(timeResult.Error);

        var settingResult = setting.Validate();
        if (settingResult.IsFailure)
            return Result.Failure<TheoryLesson>(settingResult.Error);

        return new TheoryLesson(Guid.CreateVersion7(), group, parts, instructorId, time, settingResult.Value);
    }

    /// <summary>Replaces the parts of topics the lesson covers, by hand or when topics shift after a cancellation.</summary>
    /// <param name="course">The group's course, used to check the topics.</param>
    /// <param name="parts">The parts of topics, in order.</param>
    /// <returns>A failure if the lesson is not scheduled, has attendance or the parts are not valid.</returns>
    public Result ReplaceParts(Course course, IReadOnlyList<LessonTopicPart> parts)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(parts);

        if (Status != TheoryLessonStatus.Scheduled)
            return Result.Failure(DomainErrors.TheoryLesson.NotScheduled);

        if (_attendance.Count > 0)
            return Result.Failure(DomainErrors.TheoryLesson.AttendanceAlreadyMarked);

        var partsResult = ValidateParts(course, parts);
        if (partsResult.IsFailure)
            return partsResult;

        ApplyParts(parts);

        return Result.Success();
    }

    /// <summary>Changes where the lesson is held.</summary>
    /// <param name="setting">The new setting; the caller checks that the classroom is free.</param>
    /// <returns>A failure if the lesson is not scheduled or the setting is not valid.</returns>
    public Result ChangeSetting(LessonSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);

        if (Status != TheoryLessonStatus.Scheduled)
            return Result.Failure(DomainErrors.TheoryLesson.NotScheduled);

        var settingResult = setting.Validate();
        if (settingResult.IsFailure)
            return Result.Failure(settingResult.Error);

        ApplySetting(settingResult.Value);

        return Result.Success();
    }

    /// <summary>Gives how many academic hours of a topic the lesson covers.</summary>
    /// <param name="topicId">The topic.</param>
    /// <returns>The hours of the topic the lesson covers, 0 if none.</returns>
    public int HoursOf(Guid topicId) => _parts.Where(part => part.TopicId == topicId).Sum(part => part.Hours);

    /// <summary>Gets a value indicating whether the lesson can still give way to another schedule: scheduled and unmarked.</summary>
    public bool IsReplaceable => Status == TheoryLessonStatus.Scheduled && _attendance.Count == 0;

    /// <summary>Moves a lesson that has no attendance yet and raises <see cref="TheoryLessonRescheduledDomainEvent"/>.</summary>
    /// <param name="time">The new time; it must start in the future and last at most <see cref="MaxDuration"/>.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the lesson is not scheduled, attendance has been marked, or the time is invalid.</returns>
    public Result Reschedule(TimeInterval time, DateTime utcNow)
    {
        if (Status != TheoryLessonStatus.Scheduled)
            return Result.Failure(DomainErrors.TheoryLesson.NotScheduled);

        if (_attendance.Count > 0)
            return Result.Failure(DomainErrors.TheoryLesson.AttendanceAlreadyMarked);

        var timeResult = ValidateTime(time, utcNow);
        if (timeResult.IsFailure)
            return timeResult;

        Time = time;
        RaiseDomainEvent(new TheoryLessonRescheduledDomainEvent(Id, GroupId, time.StartUtc, time.EndUtc, utcNow));

        return Result.Success();
    }

    /// <summary>Changes the instructor giving the lesson, for example a substitute.</summary>
    /// <returns>A failure if the lesson is not scheduled or the identifier is empty.</returns>
    public Result ChangeInstructor(Guid instructorId)
    {
        if (Status != TheoryLessonStatus.Scheduled)
            return Result.Failure(DomainErrors.TheoryLesson.NotScheduled);

        var instructorResult = Guard.NotEmpty(instructorId, DomainErrors.TheoryLesson.InstructorIdEmpty);
        if (instructorResult.IsFailure)
            return Result.Failure(instructorResult.Error);

        InstructorId = instructorId;

        return Result.Success();
    }

    /// <summary>Cancels a scheduled lesson and raises <see cref="TheoryLessonCancelledDomainEvent"/>, so that the group is notified.</summary>
    /// <param name="reason">Why the lesson is cancelled. Required.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the lesson is not scheduled, attendance has been marked, or the reason is invalid.</returns>
    public Result Cancel(string? reason, DateTime utcNow)
    {
        if (Status != TheoryLessonStatus.Scheduled)
            return Result.Failure(DomainErrors.TheoryLesson.NotScheduled);

        if (_attendance.Count > 0)
            return Result.Failure(DomainErrors.TheoryLesson.AttendanceAlreadyMarked);

        var reasonResult = Guard.RequiredText(
            reason, MaxCancellationReasonLength, DomainErrors.TheoryLesson.CancellationReasonEmpty, DomainErrors.TheoryLesson.CancellationReasonTooLong);
        if (reasonResult.IsFailure)
            return Result.Failure(reasonResult.Error);

        Status = TheoryLessonStatus.Cancelled;
        CancellationReason = reasonResult.Value;
        RaiseDomainEvent(new TheoryLessonCancelledDomainEvent(Id, GroupId, Time.StartUtc, reasonResult.Value, utcNow));

        return Result.Success();
    }

    /// <summary>
    /// Marks or corrects the attendance of one student and updates the theory counter of the student's contract.
    /// Completes the lesson once every current member of the group has a mark.
    /// </summary>
    /// <param name="group">The lesson's group, used to check membership and completion.</param>
    /// <param name="contract">The student's contract; a current member of the group or a guest of the lesson.</param>
    /// <param name="isPresent">Whether the student attended.</param>
    /// <param name="comment">An optional comment, for example the reason for absence.</param>
    /// <param name="markedByUserId">The instructor making the mark.</param>
    /// <param name="utcNow">The current UTC time; the lesson must have started.</param>
    /// <returns>
    /// A failure if the lesson is cancelled or has not started, the group or contract does not match, an argument is
    /// invalid, or the contract rejects the change.
    /// </returns>
    public Result MarkAttendance(
        StudyGroup group, Contract contract, bool isPresent, string? comment, Guid markedByUserId, DateTime utcNow)
    {
        if (Status == TheoryLessonStatus.Cancelled)
            return Result.Failure(DomainErrors.TheoryLesson.LessonCancelled);

        if (utcNow < Time.StartUtc)
            return Result.Failure(DomainErrors.TheoryLesson.NotStarted);

        if (group.Id != GroupId)
            return Result.Failure(DomainErrors.TheoryLesson.GroupMismatch);

        var isMember = group.Enrollments.Any(enrollment => enrollment.IsCurrent && enrollment.ContractId == contract.Id);
        var isGuest = !isMember && _guests.Exists(guest => guest.ContractId == contract.Id);
        if (!isMember && !isGuest)
            return Result.Failure(DomainErrors.TheoryLesson.NotGroupMember);

        var markResult = LessonAttendance.Validate(comment, markedByUserId);
        if (markResult.IsFailure)
            return markResult;

        var existing = _attendance.Find(mark => mark.ContractId == contract.Id);
        var wasPresent = existing?.IsPresent ?? false;

        // A guest makes up topics: their presence counts by the topics, not as a lesson of their own group.
        if (isPresent != wasPresent && isMember)
        {
            var counterResult = isPresent ? contract.RecordTheoryAttendance() : contract.RevokeTheoryAttendance();
            if (counterResult.IsFailure)
                return counterResult;
        }

        if (existing is null)
            _attendance.Add(LessonAttendance.Create(contract.Id, contract.StudentId, isPresent, comment, markedByUserId, utcNow, isGuest));
        else
            existing.Correct(isPresent, comment, markedByUserId, utcNow);

        if (Status == TheoryLessonStatus.Scheduled && EveryCurrentMemberIsMarked(group))
            Status = TheoryLessonStatus.Completed;

        return Result.Success();
    }

    /// <summary>Adds a student of another group of the same course as a guest, to make up the topics of the lesson.</summary>
    /// <param name="group">The lesson's group.</param>
    /// <param name="contract">The guest's contract; it must be active and on the group's course.</param>
    /// <param name="addedByUserId">The student themselves or a member of the staff.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the lesson is cancelled or the student cannot be its guest.</returns>
    public Result AddGuest(StudyGroup group, Contract contract, Guid addedByUserId, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(contract);

        if (Status == TheoryLessonStatus.Cancelled)
            return Result.Failure(DomainErrors.TheoryLesson.LessonCancelled);

        if (group.Id != GroupId)
            return Result.Failure(DomainErrors.TheoryLesson.GroupMismatch);

        if (contract.CourseId != group.CourseId)
            return Result.Failure(DomainErrors.TheoryLesson.GuestCourseMismatch);

        if (contract.Status != ContractStatus.Active)
            return Result.Failure(DomainErrors.TheoryLesson.GuestContractNotActive);

        if (group.Enrollments.Any(enrollment => enrollment.IsCurrent && enrollment.ContractId == contract.Id))
            return Result.Failure(DomainErrors.TheoryLesson.GuestIsMember);

        if (_guests.Exists(guest => guest.ContractId == contract.Id))
            return Result.Failure(DomainErrors.TheoryLesson.AlreadyGuest);

        _guests.Add(LessonGuest.Create(contract.Id, contract.StudentId, addedByUserId, utcNow));

        return Result.Success();
    }

    /// <summary>Removes a guest who has not been marked present.</summary>
    /// <param name="contractId">The guest's contract.</param>
    /// <returns>A failure if the student is not a guest or was marked present.</returns>
    public Result RemoveGuest(Guid contractId)
    {
        var guest = _guests.Find(item => item.ContractId == contractId);
        if (guest is null)
            return Result.Failure(DomainErrors.TheoryLesson.NotGuest);

        if (_attendance.Exists(mark => mark.ContractId == contractId && mark.IsPresent))
            return Result.Failure(DomainErrors.TheoryLesson.GuestAttended);

        _attendance.RemoveAll(mark => mark.ContractId == contractId);
        _guests.Remove(guest);

        return Result.Success();
    }

    private void ApplyParts(IReadOnlyList<LessonTopicPart> parts)
    {
        _parts.Clear();
        _parts.AddRange(parts);
        TopicId = parts[0].TopicId;
        AcademicHours = parts.Sum(part => part.Hours);
    }

    private void ApplySetting(LessonSetting setting)
    {
        Format = setting.Format;
        ClassroomId = setting.ClassroomId;
        VideoLink = setting.VideoLink;
    }

    private static Result ValidateParts(Course course, IReadOnlyList<LessonTopicPart> parts)
    {
        if (parts.Count == 0)
            return Result.Failure(DomainErrors.TheoryLesson.PartsEmpty);

        foreach (var part in parts)
        {
            var topic = course.Topics.FirstOrDefault(item => item.Id == part.TopicId);
            if (topic is null)
                return Result.Failure(DomainErrors.TheoryLesson.TopicNotInCourse);

            if (topic.AcademicHours > 0 && part.LastHour > topic.AcademicHours)
                return Result.Failure(DomainErrors.TheoryLesson.PartBeyondTopic);
        }

        var overlap = parts
            .SelectMany((part, index) => parts.Skip(index + 1).Select(other => (part, other)))
            .Any(pair => pair.part.TopicId == pair.other.TopicId
                         && pair.part.FirstHour <= pair.other.LastHour && pair.other.FirstHour <= pair.part.LastHour);
        if (overlap)
            return Result.Failure(DomainErrors.TheoryLesson.PartsOverlap);

        return parts.Sum(part => part.Hours) > MaxAcademicHours
            ? Result.Failure(DomainErrors.TheoryLesson.TooManyHours)
            : Result.Success();
    }

    private bool EveryCurrentMemberIsMarked(StudyGroup group) =>
        group.Enrollments
            .Where(enrollment => enrollment.IsCurrent)
            .All(enrollment => _attendance.Exists(mark => mark.ContractId == enrollment.ContractId));

    private static Result ValidateTime(TimeInterval time, DateTime utcNow)
    {
        if (time.StartUtc <= utcNow)
            return Result.Failure(DomainErrors.TheoryLesson.StartInPast);

        if (time.Duration > MaxDuration)
            return Result.Failure(DomainErrors.TheoryLesson.DurationTooLong);

        return Result.Success();
    }
}
