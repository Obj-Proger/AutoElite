using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Entities;

/// <summary>
/// The days a member of the staff is away: a vacation, a sick leave or another reason. While it is in force, no windows
/// open on its days, and the lessons already planned need another instructor or time.
/// </summary>
/// <remarks>Checking that a person has one absence at a time is up to the caller.</remarks>
public sealed class StaffAbsence : AuditableEntity
{
    /// <summary>The longest absence, in days.</summary>
    public const int MaxDays = 366;

    /// <summary>The longest comment and the longest note of the decision.</summary>
    public const int MaxCommentLength = 500;

    /// <summary>Gets the identifier of the staff member.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Gets why they are away.</summary>
    public AbsenceKind Kind { get; private set; }

    /// <summary>Gets the first day away.</summary>
    public DateOnly From { get; private set; }

    /// <summary>Gets the last day away.</summary>
    public DateOnly Until { get; private set; }

    /// <summary>Gets a comment, if given.</summary>
    public string? Comment { get; private set; }

    /// <summary>Gets who takes over meanwhile, if anyone was named.</summary>
    public Guid? StandInId { get; private set; }

    /// <summary>Gets what has been decided.</summary>
    public AbsenceStatus Status { get; private set; }

    /// <summary>Gets who entered the absence.</summary>
    public Guid RequestedByUserId { get; private set; }

    /// <summary>Gets who approved, declined or called it off, if anyone did.</summary>
    public Guid? DecidedByUserId { get; private set; }

    /// <summary>Gets when that was, in UTC.</summary>
    public DateTime? DecidedAtUtc { get; private set; }

    /// <summary>Gets why it was declined, if a reason was given.</summary>
    public string? DecisionNote { get; private set; }

    /// <summary>Gets a value indicating whether it waits for a decision or is in force.</summary>
    public bool IsOpen => Status is AbsenceStatus.Requested or AbsenceStatus.Approved;

    private StaffAbsence(Guid id, Guid userId, AbsenceKind kind, Guid requestedByUserId) : base(id)
    {
        UserId = userId;
        Kind = kind;
        RequestedByUserId = requestedByUserId;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private StaffAbsence()
    {
    }

    /// <summary>Enters an absence; it waits for an approval or is in force at once.</summary>
    /// <param name="userId">The staff member.</param>
    /// <param name="kind">Why they are away.</param>
    /// <param name="plan">The days, the comment and the stand-in.</param>
    /// <param name="needsApproval">Whether an administrator has to approve it.</param>
    /// <param name="requestedByUserId">Who enters it.</param>
    /// <returns>The absence, or the first validation failure encountered.</returns>
    public static Result<StaffAbsence> Enter(
        Guid userId, AbsenceKind kind, AbsencePlan plan, bool needsApproval, Guid requestedByUserId)
    {
        var userResult = Guard.NotEmpty(userId, DomainErrors.StaffAbsence.UserIdEmpty);
        if (userResult.IsFailure)
            return Result.Failure<StaffAbsence>(userResult.Error);

        var kindResult = Guard.DefinedEnum(kind, DomainErrors.StaffAbsence.KindNotDefined);
        if (kindResult.IsFailure)
            return Result.Failure<StaffAbsence>(kindResult.Error);

        var absence = new StaffAbsence(Guid.CreateVersion7(), userId, kind, requestedByUserId)
        {
            Status = needsApproval ? AbsenceStatus.Requested : AbsenceStatus.Approved
        };
        var planResult = absence.Apply(plan);

        return planResult.IsSuccess ? absence : Result.Failure<StaffAbsence>(planResult.Error);
    }

    /// <summary>Changes the days, the comment and the stand-in.</summary>
    /// <param name="plan">The new plan.</param>
    /// <param name="needsApproval">Whether an administrator has to approve the new days.</param>
    /// <returns>A failure if the absence is declined or called off, or a value does not fit.</returns>
    public Result Change(AbsencePlan plan, bool needsApproval)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (!IsOpen)
            return Result.Failure(DomainErrors.StaffAbsence.NotOpen);

        var areDaysNew = plan.From != From || plan.Until != Until;
        var result = Apply(plan);
        if (result.IsSuccess && areDaysNew && needsApproval)
            Status = AbsenceStatus.Requested;

        return result;
    }

    /// <summary>Approves the absence.</summary>
    /// <param name="decidedByUserId">The administrator.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if it does not wait for a decision.</returns>
    public Result Approve(Guid decidedByUserId, DateTime utcNow) => Decide(AbsenceStatus.Approved, decidedByUserId, null, utcNow);

    /// <summary>Declines the absence.</summary>
    /// <param name="decidedByUserId">The administrator.</param>
    /// <param name="note">Why, if a reason is given.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if it does not wait for a decision or the note is too long.</returns>
    public Result Decline(Guid decidedByUserId, string? note, DateTime utcNow)
    {
        var noteResult = Guard.OptionalText(note, MaxCommentLength, DomainErrors.StaffAbsence.CommentTooLong);

        return noteResult.IsSuccess
            ? Decide(AbsenceStatus.Declined, decidedByUserId, noteResult.Value, utcNow)
            : Result.Failure(noteResult.Error);
    }

    /// <summary>Calls the absence off; one that has begun is shortened instead, so that its days stay in the history.</summary>
    /// <param name="cancelledByUserId">Who calls it off.</param>
    /// <param name="today">The current day.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if it is declined, called off already or over.</returns>
    public Result Cancel(Guid cancelledByUserId, DateOnly today, DateTime utcNow)
    {
        if (!IsOpen)
            return Result.Failure(DomainErrors.StaffAbsence.NotOpen);

        if (Status == AbsenceStatus.Approved && Until < today)
            return Result.Failure(DomainErrors.StaffAbsence.Over);

        if (Status == AbsenceStatus.Approved && From < today)
        {
            Until = today.AddDays(-1);

            return Result.Success();
        }

        Status = AbsenceStatus.Cancelled;
        DecidedByUserId = cancelledByUserId;
        DecidedAtUtc = utcNow;

        return Result.Success();
    }

    /// <summary>Tells whether the staff member is away on a day.</summary>
    /// <param name="day">The day.</param>
    /// <returns><see langword="true"/> if the absence is in force that day.</returns>
    public bool IsAwayOn(DateOnly day) => Status == AbsenceStatus.Approved && From <= day && day <= Until;

    private Result Decide(AbsenceStatus status, Guid decidedByUserId, string? note, DateTime utcNow)
    {
        if (Status != AbsenceStatus.Requested)
            return Result.Failure(DomainErrors.StaffAbsence.AlreadyDecided);

        Status = status;
        DecidedByUserId = decidedByUserId;
        DecidedAtUtc = utcNow;
        DecisionNote = note;

        return Result.Success();
    }

    private Result Apply(AbsencePlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (plan.Until < plan.From)
            return Result.Failure(DomainErrors.StaffAbsence.EndsBeforeStart);

        if (plan.Until.DayNumber - plan.From.DayNumber >= MaxDays)
            return Result.Failure(DomainErrors.StaffAbsence.TooLong);

        if (plan.StandInId == UserId)
            return Result.Failure(DomainErrors.StaffAbsence.StandInIsAbsent);

        var commentResult = Guard.OptionalText(plan.Comment, MaxCommentLength, DomainErrors.StaffAbsence.CommentTooLong);
        if (commentResult.IsFailure)
            return Result.Failure(commentResult.Error);

        From = plan.From;
        Until = plan.Until;
        Comment = commentResult.Value;
        StandInId = plan.StandInId;

        return Result.Success();
    }
}

/// <summary>The days of an absence and what is arranged for them.</summary>
/// <param name="From">The first day away.</param>
/// <param name="Until">The last day away.</param>
/// <param name="Comment">A comment, if given.</param>
/// <param name="StandInId">Who takes over meanwhile, if anyone is named.</param>
public sealed record AbsencePlan(DateOnly From, DateOnly Until, string? Comment, Guid? StandInId);
