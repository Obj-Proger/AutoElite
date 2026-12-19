using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;

namespace AutoElite.Domain.Entities;

/// <summary>
/// An attempt at a part of the exam in the traffic police: theory or driving, booked or taken, with its outcome. The
/// staff record attempts as they learn of them; a student may report one, which counts once the staff confirm it.
/// </summary>
/// <remarks>
/// The traffic police keep the official record; the school keeps these attempts to see the student's way to the
/// licence, to give hints by the rules of the exam and to count how many pass the first time.
/// </remarks>
public sealed class StateExamAttempt : AuditableEntity
{
    /// <summary>The longest name of the office of the traffic police.</summary>
    public const int MaxOfficeLength = 200;

    /// <summary>The most penalty points a driving part can be given.</summary>
    public const int MaxPenaltyPoints = 99;

    /// <summary>The most theory mistakes that can be recorded: the theory test has 20 questions with 10 more.</summary>
    public const int MaxTheoryMistakes = 30;

    /// <summary>Gets the identifier of the contract.</summary>
    public Guid ContractId { get; private set; }

    /// <summary>Gets the identifier of the student.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Gets the part of the exam.</summary>
    public ExamKind Part { get; private set; }

    /// <summary>Gets the outcome, or that the attempt is booked.</summary>
    public StateExamOutcome Outcome { get; private set; }

    /// <summary>Gets the day of the attempt.</summary>
    public DateOnly TakenOn { get; private set; }

    /// <summary>Gets the time of the attempt, if known.</summary>
    public TimeOnly? TakenAt { get; private set; }

    /// <summary>
    /// Gets the penalty points of a driving part or the mistakes of a theory part, if known; only for a taken attempt.
    /// </summary>
    public int? Score { get; private set; }

    /// <summary>Gets the office of the traffic police, if given.</summary>
    public string? Office { get; private set; }

    /// <summary>Gets a value indicating whether the student reported the attempt.</summary>
    public bool ReportedByStudent { get; private set; }

    /// <summary>Gets who recorded the attempt: a member of staff or the student.</summary>
    public Guid RecordedBy { get; private set; }

    /// <summary>Gets who confirmed the attempt, or <see langword="null"/> while a student's report waits.</summary>
    public Guid? ConfirmedBy { get; private set; }

    /// <summary>Gets when the attempt was confirmed, in UTC, or <see langword="null"/> while it waits.</summary>
    public DateTime? ConfirmedAtUtc { get; private set; }

    /// <summary>Gets a value indicating whether the attempt counts: recorded by the staff or confirmed by them.</summary>
    public bool IsConfirmed => ConfirmedAtUtc is not null;

    private StateExamAttempt(Guid id, Guid contractId, Guid studentId, Guid recordedBy, bool reportedByStudent)
        : base(id)
    {
        ContractId = contractId;
        StudentId = studentId;
        RecordedBy = recordedBy;
        ReportedByStudent = reportedByStudent;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private StateExamAttempt()
    {
    }

    /// <summary>
    /// Records an attempt. One recorded by the staff counts at once; one reported by the student waits for the staff to
    /// confirm it and raises <see cref="StateExamReportedDomainEvent"/>.
    /// </summary>
    /// <param name="contract">The contract of the student.</param>
    /// <param name="details">What the attempt was.</param>
    /// <param name="recordedBy">The user recording the attempt.</param>
    /// <param name="byStudent">Whether the student reports it.</param>
    /// <param name="today">The current day of the school.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="id">
    /// The identifier the client chose, so that a report sent again from a queue of the device is not recorded twice; a
    /// new one if <see langword="null"/>.
    /// </param>
    /// <returns>The attempt, or a failure if the contract is terminated or a value is not valid.</returns>
    public static Result<StateExamAttempt> Record(
        Contract contract, StateExamDetails details, Guid recordedBy, bool byStudent, DateOnly today, DateTime utcNow, Guid? id = null)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(details);

        if (id == Guid.Empty)
            return Result.Failure<StateExamAttempt>(DomainErrors.StateExamAttempt.IdEmpty);

        if (contract.Status == ContractStatus.Terminated)
            return Result.Failure<StateExamAttempt>(DomainErrors.StateExamAttempt.ContractTerminated);

        var userResult = Guard.NotEmpty(recordedBy, DomainErrors.StateExamAttempt.UserIdEmpty);
        if (userResult.IsFailure)
            return Result.Failure<StateExamAttempt>(userResult.Error);

        var attempt = new StateExamAttempt(id ?? Guid.CreateVersion7(), contract.Id, contract.StudentId, recordedBy, byStudent);
        var applied = attempt.Apply(details, today);
        if (applied.IsFailure)
            return Result.Failure<StateExamAttempt>(applied.Error);

        if (byStudent)
            attempt.RaiseDomainEvent(new StateExamReportedDomainEvent(attempt.Id, attempt.ContractId, attempt.StudentId, utcNow));
        else
            attempt.Confirm(recordedBy, utcNow);

        return attempt;
    }

    /// <summary>
    /// Changes the attempt. A change by the staff also confirms it; the student may change only a report not yet
    /// confirmed.
    /// </summary>
    /// <param name="details">What the attempt was.</param>
    /// <param name="changedBy">The user making the change.</param>
    /// <param name="byStudent">Whether the student changes their report.</param>
    /// <param name="today">The current day of the school.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the student changes a confirmed attempt or a value is not valid.</returns>
    public Result Update(StateExamDetails details, Guid changedBy, bool byStudent, DateOnly today, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(details);

        var userResult = Guard.NotEmpty(changedBy, DomainErrors.StateExamAttempt.UserIdEmpty);
        if (userResult.IsFailure)
            return Result.Failure(userResult.Error);

        if (byStudent && IsConfirmed)
            return Result.Failure(DomainErrors.StateExamAttempt.AlreadyConfirmed);

        var applied = Apply(details, today);
        if (applied.IsFailure)
            return applied;

        if (!byStudent)
            Confirm(changedBy, utcNow);

        return Result.Success();
    }

    /// <summary>Confirms a student's report, so that it counts.</summary>
    /// <param name="confirmedBy">The member of staff confirming it.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the attempt is already confirmed or the identifier is empty.</returns>
    public Result ConfirmReport(Guid confirmedBy, DateTime utcNow)
    {
        var userResult = Guard.NotEmpty(confirmedBy, DomainErrors.StateExamAttempt.UserIdEmpty);
        if (userResult.IsFailure)
            return Result.Failure(userResult.Error);

        if (IsConfirmed)
            return Result.Failure(DomainErrors.StateExamAttempt.AlreadyConfirmed);

        Confirm(confirmedBy, utcNow);

        return Result.Success();
    }

    private void Confirm(Guid confirmedBy, DateTime utcNow)
    {
        ConfirmedBy = confirmedBy;
        ConfirmedAtUtc = utcNow;
    }

    private Result Apply(StateExamDetails details, DateOnly today)
    {
        var partResult = Guard.DefinedEnum(details.Part, DomainErrors.StateExamAttempt.PartNotDefined);
        if (partResult.IsFailure)
            return Result.Failure(partResult.Error);

        var outcomeResult = Guard.DefinedEnum(details.Outcome, DomainErrors.StateExamAttempt.OutcomeNotDefined);
        if (outcomeResult.IsFailure)
            return Result.Failure(outcomeResult.Error);

        // A booked attempt may be on any day; a taken one is not in the future, with a day of slack for time zones.
        if (details.Outcome != StateExamOutcome.Planned && details.TakenOn > today.AddDays(1))
            return Result.Failure(DomainErrors.StateExamAttempt.TakenInFuture);

        if (details.Score is { } score)
        {
            var max = details.Part == ExamKind.Practice ? MaxPenaltyPoints : MaxTheoryMistakes;
            if (details.Outcome is StateExamOutcome.Planned or StateExamOutcome.NoShow || score < 0 || score > max)
                return Result.Failure(DomainErrors.StateExamAttempt.ScoreOutOfRange);
        }

        var officeResult = Guard.OptionalText(details.Office, MaxOfficeLength, DomainErrors.StateExamAttempt.OfficeTooLong);
        if (officeResult.IsFailure)
            return Result.Failure(officeResult.Error);

        Part = details.Part;
        Outcome = details.Outcome;
        TakenOn = details.TakenOn;
        TakenAt = details.TakenAt;
        Score = details.Score;
        Office = officeResult.Value;

        return Result.Success();
    }
}

/// <summary>What an attempt at the exam in the traffic police was.</summary>
/// <param name="Part">The part of the exam.</param>
/// <param name="Outcome">The outcome, or that the attempt is booked.</param>
/// <param name="TakenOn">The day of the attempt.</param>
/// <param name="TakenAt">The time of the attempt, if known.</param>
/// <param name="Score">The penalty points of a driving part or the mistakes of a theory part, if known.</param>
/// <param name="Office">The office of the traffic police, if given.</param>
public sealed record StateExamDetails(
    ExamKind Part, StateExamOutcome Outcome, DateOnly TakenOn, TimeOnly? TakenAt, int? Score, string? Office);
