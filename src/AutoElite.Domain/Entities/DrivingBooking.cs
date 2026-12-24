using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A student's booking of a <see cref="DrivingSlot"/>, with the outcome of the lesson. Part of the slot aggregate;
/// a cancelled booking is kept as history.
/// </summary>
public sealed class DrivingBooking : BaseEntity
{
    private readonly List<SkillGrade> _skillGrades = [];

    /// <summary>Gets the identifier of the student's contract.</summary>
    public Guid ContractId { get; private set; }

    /// <summary>Gets the identifier of the student, copied from the contract.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Gets the UTC time the booking was made.</summary>
    public DateTime BookedAtUtc { get; private set; }

    /// <summary>Gets the staff member who booked for the student, or <see langword="null"/> if the student did.</summary>
    public Guid? BookedByUserId { get; private set; }

    /// <summary>Gets what the staff member told the student about the lesson when booking, if anything.</summary>
    public string? BookingComment { get; private set; }

    /// <summary>Gets the booking status.</summary>
    public DrivingBookingStatus Status { get; private set; }

    /// <summary>Gets the UTC time the booking was cancelled, if it was.</summary>
    public DateTime? CancelledAtUtc { get; private set; }

    /// <summary>Gets the identifier of the user who cancelled the booking, if it was cancelled.</summary>
    public Guid? CancelledByUserId { get; private set; }

    /// <summary>Gets the reason for the cancellation, if it was cancelled.</summary>
    public string? CancellationReason { get; private set; }

    /// <summary>Gets a value indicating whether the student cancelled later than the school lets them freely.</summary>
    public bool IsLateCancellation { get; private set; }

    /// <summary>Gets the hours written off the contract because the student missed the lesson, if any.</summary>
    public decimal? BurnedHours { get; private set; }

    /// <summary>Gets the service line added to the contract because the student missed the lesson, if any.</summary>
    public Guid? ChargedServiceLineId { get; private set; }

    /// <summary>Gets when the school took back what followed the missed lesson, in UTC, if it did.</summary>
    public DateTime? ForgivenAtUtc { get; private set; }

    /// <summary>Gets who took back what followed the missed lesson, if anyone did.</summary>
    public Guid? ForgivenByUserId { get; private set; }

    /// <summary>Gets why it was taken back.</summary>
    public string? ForgivenessReason { get; private set; }

    /// <summary>Gets a value indicating whether the missed lesson cost the student something that is not taken back.</summary>
    public bool HasConsequence => ForgivenAtUtc is null && (BurnedHours is not null || ChargedServiceLineId is not null);

    /// <summary>Gets the actual length of the lesson in hours, once it has taken place.</summary>
    public decimal? ActualHours { get; private set; }

    /// <summary>Gets the instructor's grades per skill, once the lesson has taken place.</summary>
    public IReadOnlyList<SkillGrade> SkillGrades => _skillGrades.AsReadOnly();

    /// <summary>Gets the average of <see cref="SkillGrades"/> rounded to two decimals, or <see langword="null"/> if none were given.</summary>
    public decimal? AverageGrade => AverageOf(_skillGrades);

    /// <summary>Gets the instructor's note to the student, if any.</summary>
    public string? InstructorNote { get; private set; }

    /// <summary>Gets the instructor's note that only instructors and staff read, if any.</summary>
    public string? ColleagueNote { get; private set; }

    /// <summary>Gets the odometer of the vehicle at the end of the lesson, if written down.</summary>
    public int? OdometerKm { get; private set; }

    /// <summary>Gets the UTC time the lesson was completed or the no-show was recorded.</summary>
    public DateTime? CompletedAtUtc { get; private set; }

    /// <summary>Gets the student's rating of the lesson from 1 to 5, if the student rated it.</summary>
    public int? StudentRating { get; private set; }

    /// <summary>Gets the student's comment on the lesson, if any.</summary>
    public string? StudentComment { get; private set; }

    /// <summary>Gets the UTC time the student rated the lesson, if they did.</summary>
    public DateTime? RatedAtUtc { get; private set; }

    private DrivingBooking(
        Guid id, Guid contractId, Guid studentId, DateTime bookedAtUtc, Guid? bookedByUserId, string? bookingComment)
        : base(id)
    {
        ContractId = contractId;
        StudentId = studentId;
        BookedAtUtc = bookedAtUtc;
        BookedByUserId = bookedByUserId;
        BookingComment = bookingComment;
        Status = DrivingBookingStatus.Active;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private DrivingBooking()
    {
    }

    /// <summary>Averages skill grades and rounds to two decimals; <see langword="null"/> for no grades.</summary>
    internal static decimal? AverageOf(IReadOnlyCollection<SkillGrade> skillGrades) =>
        skillGrades.Count == 0
            ? null
            : decimal.Round(skillGrades.Average(grade => (decimal)grade.Grade), 2, MidpointRounding.AwayFromZero);

    internal static DrivingBooking Create(
        Guid contractId, Guid studentId, DateTime utcNow, Guid? bookedByUserId, string? comment) =>
        new(Guid.CreateVersion7(), contractId, studentId, utcNow, bookedByUserId, comment);

    internal void Cancel(Guid? cancelledByUserId, string reason, DateTime utcNow)
    {
        Status = DrivingBookingStatus.Cancelled;
        CancelledByUserId = cancelledByUserId;
        CancellationReason = reason;
        CancelledAtUtc = utcNow;
    }

    internal void MarkCancelledLate() => IsLateCancellation = true;

    internal void BurnHours(decimal hours) => BurnedHours = hours;

    internal void ChargeService(Guid lineId) => ChargedServiceLineId = lineId;

    internal void Forgive(Guid forgivenByUserId, string reason, DateTime utcNow)
    {
        ForgivenByUserId = forgivenByUserId;
        ForgivenessReason = reason;
        ForgivenAtUtc = utcNow;
    }

    internal void Complete(LessonOutcome outcome, DateTime utcNow)
    {
        Status = DrivingBookingStatus.Completed;
        ActualHours = outcome.ActualHours;
        _skillGrades.AddRange(outcome.SkillGrades);
        InstructorNote = outcome.StudentNote;
        ColleagueNote = outcome.ColleagueNote;
        OdometerKm = outcome.OdometerKm;
        CompletedAtUtc = utcNow;
    }

    internal void MarkNoShow(string? studentNote, string? colleagueNote, DateTime utcNow)
    {
        Status = DrivingBookingStatus.NoShow;
        InstructorNote = studentNote;
        ColleagueNote = colleagueNote;
        CompletedAtUtc = utcNow;
    }

    internal void Rate(int rating, string? comment, DateTime utcNow)
    {
        StudentRating = rating;
        StudentComment = comment;
        RatedAtUtc = utcNow;
    }
}
