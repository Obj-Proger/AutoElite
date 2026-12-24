using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;
using AutoElite.Domain.Policies;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A window a driving instructor offers for a practical lesson, with a vehicle and optionally a place to meet, and the
/// bookings students made for it.
/// </summary>
/// <remarks>
/// <para>
/// At most one booking is active at a time, so the slot cannot be booked twice. A cancelled booking frees the slot for
/// another student and is kept as history.
/// </para>
/// <para>
/// Overlaps between slots of the same instructor or vehicle, and between bookings of the same student, involve other
/// slots and are prevented by the application layer and a database exclusion constraint.
/// </para>
/// <para>
/// Completing the lesson adds the actual hours and the average skill grade to the student's contract in the same call;
/// the caller saves the slot and the contract in one unit of work.
/// </para>
/// </remarks>
public sealed class DrivingSlot : AuditableEntity
{
    /// <summary>The longest slot that can be offered.</summary>
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(4);

    /// <summary>The longest reason of a cancellation or withdrawal.</summary>
    public const int MaxReasonLength = 1000;

    /// <summary>The longest instructor note or student comment.</summary>
    public const int MaxNoteLength = 2000;
    private const int MinRating = 1;
    private const int MaxRating = 5;

    private readonly List<DrivingBooking> _bookings = [];

    /// <summary>Gets the identifier of the driving instructor.</summary>
    public Guid InstructorId { get; private set; }

    /// <summary>Gets the identifier of the vehicle.</summary>
    public Guid VehicleId { get; private set; }

    /// <summary>Gets the licence category of the vehicle, copied when the slot was offered.</summary>
    public LicenseCategory Category { get; private set; }

    /// <summary>Gets the gearbox of the vehicle, copied when the slot was offered.</summary>
    public Transmission Transmission { get; private set; }

    /// <summary>Gets the place of the catalogue the lesson starts at, if chosen.</summary>
    public Guid? PlaceId { get; private set; }

    /// <summary>Gets the place in the instructor's own words, if it is not in the catalogue.</summary>
    public string? PlaceText { get; private set; }

    /// <summary>Gets when the lesson takes place.</summary>
    public TimeInterval Time { get; private set; } = null!;

    /// <summary>Gets the slot status.</summary>
    public DrivingSlotStatus Status { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the free slot was withdrawn by the system while its vehicle cannot be used; it opens
    /// again when the vehicle returns.
    /// </summary>
    public bool IsPaused { get; private set; }

    /// <summary>Gets the student from the waiting list the free slot is held for, if any.</summary>
    public Guid? HeldForStudentId { get; private set; }

    /// <summary>Gets until when the free slot is held, in UTC.</summary>
    public DateTime? HeldUntilUtc { get; private set; }

    /// <summary>Gets the length of the slot in hours.</summary>
    public decimal Hours => decimal.Round((decimal)Time.Duration.TotalHours, 2, MidpointRounding.AwayFromZero);

    /// <summary>Gets all bookings of the slot, including cancelled ones, in the order they were made.</summary>
    public IReadOnlyList<DrivingBooking> Bookings => _bookings.AsReadOnly();

    /// <summary>
    /// Gets the booking that holds or held the lesson: the active one, or the completed or no-show one once the slot is
    /// completed; <see langword="null"/> otherwise.
    /// </summary>
    public DrivingBooking? CurrentBooking =>
        _bookings.Find(booking => booking.Status is not DrivingBookingStatus.Cancelled);

    private DrivingSlot(Guid id, Guid instructorId, Vehicle vehicle, LessonPlace place, TimeInterval time)
        : base(id)
    {
        InstructorId = instructorId;
        VehicleId = vehicle.Id;
        Category = vehicle.Category;
        Transmission = vehicle.Transmission;
        PlaceId = place.PlaceId;
        PlaceText = place.Text;
        Time = time;
        Status = DrivingSlotStatus.Available;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private DrivingSlot()
    {
    }

    /// <summary>Offers a new slot for booking.</summary>
    /// <param name="instructorId">The driving instructor; checking the role is up to the caller.</param>
    /// <param name="vehicle">The vehicle; it must be active. Its category and gearbox are copied.</param>
    /// <param name="place">Where the lesson starts.</param>
    /// <param name="time">When the lesson takes place; it must start in the future and last at most <see cref="MaxDuration"/>.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The slot, or the first validation failure encountered.</returns>
    public static Result<DrivingSlot> Offer(
        Guid instructorId, Vehicle vehicle, LessonPlace place, TimeInterval time, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(place);

        var instructorResult = Guard.NotEmpty(instructorId, DomainErrors.DrivingSlot.InstructorIdEmpty);
        if (instructorResult.IsFailure)
            return Result.Failure<DrivingSlot>(instructorResult.Error);

        if (!vehicle.IsActive)
            return Result.Failure<DrivingSlot>(DomainErrors.DrivingSlot.VehicleInactive);

        var timeResult = ValidateTime(time, utcNow);
        if (timeResult.IsFailure)
            return Result.Failure<DrivingSlot>(timeResult.Error);

        return new DrivingSlot(Guid.CreateVersion7(), instructorId, vehicle, place, time);
    }

    /// <summary>Books the slot for the student of a contract and raises <see cref="DrivingLessonBookedDomainEvent"/>.</summary>
    /// <param name="contract">The student's contract; it must be active and for the vehicle's licence category and gearbox.</param>
    /// <param name="utcNow">The current UTC time; the lesson must not have started.</param>
    /// <param name="bookedByUserId">The staff member who books for the student; <see langword="null"/> when the student books.</param>
    /// <param name="comment">What the staff member tells the student about the lesson, if anything.</param>
    /// <returns>
    /// The booking, or a failure if the slot is not available, is held for another student or has started, or the
    /// contract does not fit.
    /// </returns>
    public Result<DrivingBooking> Book(Contract contract, DateTime utcNow, Guid? bookedByUserId = null, string? comment = null)
    {
        if (Status != DrivingSlotStatus.Available)
            return Result.Failure<DrivingBooking>(DomainErrors.DrivingSlot.NotAvailable);

        if (utcNow >= Time.StartUtc)
            return Result.Failure<DrivingBooking>(DomainErrors.DrivingSlot.AlreadyStarted);

        if (contract.Status != ContractStatus.Active)
            return Result.Failure<DrivingBooking>(DomainErrors.DrivingSlot.ContractNotActive);

        if (contract.Category != Category)
            return Result.Failure<DrivingBooking>(DomainErrors.DrivingSlot.CategoryMismatch);

        if (contract.Transmission != Transmission)
            return Result.Failure<DrivingBooking>(DomainErrors.DrivingSlot.TransmissionMismatch);

        if (IsHeldAt(utcNow) && HeldForStudentId != contract.StudentId)
            return Result.Failure<DrivingBooking>(DomainErrors.DrivingSlot.HeldForAnother);

        var commentResult = Guard.OptionalText(comment, MaxReasonLength, DomainErrors.DrivingSlot.BookingCommentTooLong);
        if (commentResult.IsFailure)
            return Result.Failure<DrivingBooking>(commentResult.Error);

        var booking = DrivingBooking.Create(contract.Id, contract.StudentId, utcNow, bookedByUserId, commentResult.Value);
        _bookings.Add(booking);
        ReleaseHold();
        Status = DrivingSlotStatus.Booked;
        RaiseDomainEvent(new DrivingLessonBookedDomainEvent(
            Id, booking.Id, InstructorId, contract.StudentId, Time.StartUtc, utcNow, bookedByUserId));

        return booking;
    }

    /// <summary>Tells whether the free slot is held for a student from the waiting list.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns><see langword="true"/> while the hold lasts.</returns>
    public bool IsHeldAt(DateTime utcNow) => HeldForStudentId is not null && HeldUntilUtc > utcNow;

    /// <summary>Holds the free slot for a student from the waiting list, so that nobody else books it meanwhile.</summary>
    /// <param name="studentId">The student.</param>
    /// <param name="untilUtc">Until when, in UTC.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the slot is not free, has started or is held already.</returns>
    public Result HoldFor(Guid studentId, DateTime untilUtc, DateTime utcNow)
    {
        if (Status != DrivingSlotStatus.Available)
            return Result.Failure(DomainErrors.DrivingSlot.NotAvailable);

        if (utcNow >= Time.StartUtc)
            return Result.Failure(DomainErrors.DrivingSlot.AlreadyStarted);

        if (IsHeldAt(utcNow))
            return Result.Failure(DomainErrors.DrivingSlot.HeldForAnother);

        HeldForStudentId = studentId;
        HeldUntilUtc = untilUtc;

        return Result.Success();
    }

    /// <summary>Lets everyone book the slot again.</summary>
    public void ReleaseHold()
    {
        HeldForStudentId = null;
        HeldUntilUtc = null;
    }

    /// <summary>Changes where the lesson starts.</summary>
    /// <param name="place">The new place.</param>
    /// <returns>A failure if the slot is completed or withdrawn.</returns>
    public Result ChangePlace(LessonPlace place)
    {
        ArgumentNullException.ThrowIfNull(place);

        if (Status is not (DrivingSlotStatus.Available or DrivingSlotStatus.Booked))
            return Result.Failure(DomainErrors.DrivingSlot.NotOpen);

        PlaceId = place.PlaceId;
        PlaceText = place.Text;

        return Result.Success();
    }

    /// <summary>
    /// Moves the slot to another time, instructor or vehicle, and raises <see cref="DrivingLessonMovedDomainEvent"/> if it
    /// is booked.
    /// </summary>
    /// <param name="instructorId">The instructor after the move; checking the role is up to the caller.</param>
    /// <param name="vehicle">The vehicle after the move; for a booked lesson, of the same category and gearbox.</param>
    /// <param name="time">The time after the move; it must start in the future.</param>
    /// <param name="movedByUserId">The staff member who moves the lesson.</param>
    /// <param name="utcNow">The current UTC time; the lesson must not have started.</param>
    /// <returns>A failure if the slot is over, or a value does not fit.</returns>
    public Result Move(Guid instructorId, Vehicle vehicle, TimeInterval time, Guid movedByUserId, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        ArgumentNullException.ThrowIfNull(time);

        if (Status is not (DrivingSlotStatus.Available or DrivingSlotStatus.Booked))
            return Result.Failure(DomainErrors.DrivingSlot.NotOpen);

        if (utcNow >= Time.StartUtc)
            return Result.Failure(DomainErrors.DrivingSlot.AlreadyStarted);

        if (instructorId == Guid.Empty)
            return Result.Failure(DomainErrors.DrivingSlot.InstructorIdEmpty);

        if (!vehicle.IsActive)
            return Result.Failure(DomainErrors.DrivingSlot.VehicleInactive);

        if (Status == DrivingSlotStatus.Booked && vehicle.Category != Category)
            return Result.Failure(DomainErrors.DrivingSlot.CategoryMismatch);

        if (Status == DrivingSlotStatus.Booked && vehicle.Transmission != Transmission)
            return Result.Failure(DomainErrors.DrivingSlot.TransmissionMismatch);

        var timeResult = ValidateTime(time, utcNow);
        if (timeResult.IsFailure)
            return timeResult;

        var (previousInstructorId, previousStartUtc) = (InstructorId, Time.StartUtc);
        InstructorId = instructorId;
        VehicleId = vehicle.Id;
        Category = vehicle.Category;
        Transmission = vehicle.Transmission;
        Time = time;
        ReleaseHold();

        if (CurrentBooking is { } booking)
        {
            RaiseDomainEvent(new DrivingLessonMovedDomainEvent(
                Id, booking.StudentId, previousInstructorId, instructorId, previousStartUtc, time.StartUtc, movedByUserId, utcNow));
        }

        return Result.Success();
    }

    /// <summary>
    /// Cancels the active booking before the lesson starts, frees the slot and raises
    /// <see cref="DrivingBookingCancelledDomainEvent"/>. A student who cancels later than the school allows bears what the
    /// school set for it; staff cancel without a consequence.
    /// </summary>
    /// <param name="contract">The contract of the active booking.</param>
    /// <param name="cancelledByUserId">The student, instructor or staff member cancelling; <see langword="null"/> for the system.</param>
    /// <param name="reason">Why the booking is cancelled. Required.</param>
    /// <param name="terms">Until when a student cancels freely and what follows later.</param>
    /// <param name="utcNow">The current UTC time; the lesson must not have started.</param>
    /// <returns>A failure if there is no active booking, the lesson has started, or an argument is invalid.</returns>
    public Result CancelBooking(
        Contract contract, Guid? cancelledByUserId, string? reason, MissedLessonTerms terms, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(terms);

        if (Status != DrivingSlotStatus.Booked)
            return Result.Failure(DomainErrors.DrivingSlot.NotBooked);

        if (utcNow >= Time.StartUtc)
            return Result.Failure(DomainErrors.DrivingSlot.AlreadyStarted);

        var booking = CurrentBooking!;
        if (booking.ContractId != contract.Id)
            return Result.Failure(DomainErrors.DrivingSlot.ContractMismatch);

        var argumentsResult = ValidateCancellation(cancelledByUserId, reason);
        if (argumentsResult.IsFailure)
            return argumentsResult;

        CancelActiveBooking(cancelledByUserId, argumentsResult.Value, utcNow);
        Status = DrivingSlotStatus.Available;

        if (cancelledByUserId == booking.StudentId && Time.StartUtc - utcNow < terms.FreeCancellationNotice)
        {
            booking.MarkCancelledLate();
            Apply(terms, contract, booking, isNoShow: false, utcNow);
        }

        return Result.Success();
    }

    /// <summary>
    /// Withdraws the slot, for example when the instructor is ill. An active booking is cancelled with the same reason,
    /// and <see cref="DrivingBookingCancelledDomainEvent"/> notifies the student.
    /// </summary>
    /// <param name="withdrawnByUserId">The instructor or staff member withdrawing the slot.</param>
    /// <param name="reason">Why the slot is withdrawn. Required.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the slot is completed or already withdrawn, or an argument is invalid.</returns>
    public Result Withdraw(Guid? withdrawnByUserId, string? reason, DateTime utcNow)
    {
        if (Status is not (DrivingSlotStatus.Available or DrivingSlotStatus.Booked))
            return Result.Failure(DomainErrors.DrivingSlot.NotOpen);

        var argumentsResult = ValidateCancellation(withdrawnByUserId, reason);
        if (argumentsResult.IsFailure)
            return argumentsResult;

        if (Status == DrivingSlotStatus.Booked)
            CancelActiveBooking(withdrawnByUserId, argumentsResult.Value, utcNow);

        Status = DrivingSlotStatus.Withdrawn;
        ReleaseHold();

        return Result.Success();
    }

    /// <summary>Withdraws a free slot for as long as its vehicle cannot be used.</summary>
    /// <returns>A failure if the slot is not free: a booked lesson is moved by the office instead.</returns>
    public Result Pause()
    {
        if (Status != DrivingSlotStatus.Available)
            return Result.Failure(DomainErrors.DrivingSlot.NotAvailable);

        Status = DrivingSlotStatus.Withdrawn;
        IsPaused = true;
        ReleaseHold();

        return Result.Success();
    }

    /// <summary>Opens a paused slot again; whether the instructor and the vehicle are free is up to the caller.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the slot is not paused or its time has come.</returns>
    public Result Resume(DateTime utcNow)
    {
        if (!IsPaused)
            return Result.Failure(DomainErrors.DrivingSlot.NotPaused);

        if (Time.StartUtc <= utcNow)
            return Result.Failure(DomainErrors.DrivingSlot.AlreadyStarted);

        Status = DrivingSlotStatus.Available;
        IsPaused = false;

        return Result.Success();
    }

    /// <summary>
    /// Completes the lesson: records the actual hours, the skill grades and the notes, adds the hours and the average grade
    /// to the contract, and raises <see cref="DrivingLessonCompletedDomainEvent"/> so the student is invited to rate it.
    /// </summary>
    /// <param name="contract">The contract of the active booking.</param>
    /// <param name="outcome">The hours, the grades and the notes.</param>
    /// <param name="qualityWindowSize">The school's quality window, passed to the contract.</param>
    /// <param name="utcNow">The current UTC time; the lesson must have started.</param>
    /// <returns>A failure if there is no active booking, the lesson has not started, or an argument or the contract rejects the change.</returns>
    public Result Complete(Contract contract, LessonOutcome outcome, int qualityWindowSize, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(outcome);

        var bookingResult = GetActiveBookingForLessonOutcome(contract.Id, utcNow);
        if (bookingResult.IsFailure)
            return bookingResult;

        if (outcome.SkillGrades.Select(grade => grade.SkillId).Distinct().Count() != outcome.SkillGrades.Count)
            return Result.Failure(DomainErrors.DrivingSlot.DuplicateSkillGrade);

        if (outcome.OdometerKm is < 0 or > LessonOutcome.MaxOdometerKm)
            return Result.Failure(DomainErrors.DrivingSlot.OdometerOutOfRange);

        var notesResult = ValidateNotes(outcome.StudentNote, outcome.ColleagueNote);
        if (notesResult.IsFailure)
            return notesResult;

        var contractResult = contract.RecordPracticeLesson(
            outcome.ActualHours, DrivingBooking.AverageOf(outcome.SkillGrades), qualityWindowSize);
        if (contractResult.IsFailure)
            return contractResult;

        var booking = bookingResult.Value;
        booking.Complete(outcome with { StudentNote = notesResult.Value.Student, ColleagueNote = notesResult.Value.Colleague }, utcNow);
        Status = DrivingSlotStatus.Completed;
        RaiseDomainEvent(new DrivingLessonCompletedDomainEvent(Id, booking.Id, InstructorId, booking.StudentId, utcNow));

        return Result.Success();
    }

    /// <summary>
    /// Records that the student did not show up. They bear what the school set for it, and nothing counts as driven.
    /// </summary>
    /// <param name="contract">The contract of the active booking.</param>
    /// <param name="studentNote">A note the student reads, if any.</param>
    /// <param name="colleagueNote">A note only instructors and staff read, if any.</param>
    /// <param name="terms">What follows a no-show.</param>
    /// <param name="utcNow">The current UTC time; the lesson must have started.</param>
    /// <returns>A failure if there is no active booking, the lesson has not started, or the note is too long.</returns>
    public Result MarkNoShow(
        Contract contract, string? studentNote, string? colleagueNote, MissedLessonTerms terms, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(terms);

        var bookingResult = GetActiveBookingForLessonOutcome(contract.Id, utcNow);
        if (bookingResult.IsFailure)
            return bookingResult;

        var notesResult = ValidateNotes(studentNote, colleagueNote);
        if (notesResult.IsFailure)
            return notesResult;

        var booking = bookingResult.Value;
        booking.MarkNoShow(notesResult.Value.Student, notesResult.Value.Colleague, utcNow);
        Status = DrivingSlotStatus.Completed;
        Apply(terms, contract, booking, isNoShow: true, utcNow);

        return Result.Success();
    }

    /// <summary>
    /// Takes back what followed a missed lesson: returns the hours written off, or takes the charged service off the
    /// contract, and raises <see cref="MissedLessonForgivenDomainEvent"/>.
    /// </summary>
    /// <param name="bookingId">The booking of the missed lesson.</param>
    /// <param name="contract">Its contract; it must be active.</param>
    /// <param name="forgivenByUserId">The staff member who decides so.</param>
    /// <param name="reason">Why. Required.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if nothing followed or it was taken back before, or the contract rejects the change.</returns>
    public Result ForgiveMissedLesson(Guid bookingId, Contract contract, Guid forgivenByUserId, string? reason, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(contract);

        var booking = _bookings.Find(item => item.Id == bookingId);
        if (booking is null || booking.ContractId != contract.Id)
            return Result.Failure(DomainErrors.DrivingSlot.ContractMismatch);

        if (!booking.HasConsequence)
            return Result.Failure(DomainErrors.DrivingSlot.NothingToForgive);

        var reasonResult = ValidateCancellation(forgivenByUserId, reason);
        if (reasonResult.IsFailure)
            return reasonResult;

        var contractResult = booking.BurnedHours is { } hours
            ? contract.ReturnPracticeHours(hours)
            : contract.TakeOffCharge(booking.ChargedServiceLineId!.Value);
        if (contractResult.IsFailure)
            return contractResult;

        booking.Forgive(forgivenByUserId, reasonResult.Value, utcNow);
        RaiseDomainEvent(new MissedLessonForgivenDomainEvent(
            Id, booking.Id, contract.Id, booking.StudentId, booking.BurnedHours, Time.StartUtc, utcNow));

        return Result.Success();
    }

    /// <summary>
    /// Records the student's rating of a completed lesson. A rating at or below <paramref name="lowRatingThreshold"/>
    /// raises <see cref="LowDrivingLessonRatingDomainEvent"/> so the responsible managers are notified.
    /// </summary>
    /// <param name="rating">The rating from 1 to 5.</param>
    /// <param name="comment">An optional comment.</param>
    /// <param name="lowRatingThreshold">The school's threshold for a low rating.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the lesson was not completed, it was already rated, or an argument is invalid.</returns>
    public Result Rate(int rating, string? comment, int lowRatingThreshold, DateTime utcNow)
    {
        var booking = CurrentBooking;
        if (booking is not { Status: DrivingBookingStatus.Completed })
            return Result.Failure(DomainErrors.DrivingSlot.LessonNotCompleted);

        if (booking.StudentRating is not null)
            return Result.Failure(DomainErrors.DrivingSlot.AlreadyRated);

        if (rating is < MinRating or > MaxRating)
            return Result.Failure(DomainErrors.DrivingSlot.RatingOutOfRange);

        var commentResult = Guard.OptionalText(comment, MaxNoteLength, DomainErrors.DrivingSlot.RatingCommentTooLong);
        if (commentResult.IsFailure)
            return Result.Failure(commentResult.Error);

        booking.Rate(rating, commentResult.Value, utcNow);

        if (rating <= lowRatingThreshold)
            RaiseDomainEvent(new LowDrivingLessonRatingDomainEvent(Id, booking.Id, InstructorId, booking.StudentId, rating, utcNow));

        return Result.Success();
    }

    private Result<DrivingBooking> GetActiveBookingForLessonOutcome(Guid contractId, DateTime utcNow)
    {
        if (Status != DrivingSlotStatus.Booked)
            return Result.Failure<DrivingBooking>(DomainErrors.DrivingSlot.NotBooked);

        if (utcNow < Time.StartUtc)
            return Result.Failure<DrivingBooking>(DomainErrors.DrivingSlot.NotStarted);

        var booking = CurrentBooking!;
        if (booking.ContractId != contractId)
            return Result.Failure<DrivingBooking>(DomainErrors.DrivingSlot.ContractMismatch);

        return booking;
    }

    // A closed contract cannot change any more, so nothing follows on it.
    private void Apply(MissedLessonTerms terms, Contract contract, DrivingBooking booking, bool isNoShow, DateTime utcNow)
    {
        string? chargedService = null;
        if (terms.Consequence == MissedLessonConsequence.BurnHours && contract.BurnPracticeHours(Hours).IsSuccess)
        {
            booking.BurnHours(Hours);
        }
        else if (terms is { Consequence: MissedLessonConsequence.ChargeService, Service: { } service }
            && contract.Charge(service, utcNow) is { IsSuccess: true } line)
        {
            booking.ChargeService(line.Value.Id);
            chargedService = service.Name;
        }

        RaiseDomainEvent(new DrivingLessonMissedDomainEvent(
            Id, booking.Id, contract.Id, booking.StudentId, isNoShow, booking.BurnedHours, chargedService, Time.StartUtc, utcNow));
    }

    private void CancelActiveBooking(Guid? cancelledByUserId, string reason, DateTime utcNow)
    {
        var booking = CurrentBooking!;
        booking.Cancel(cancelledByUserId, reason, utcNow);
        RaiseDomainEvent(new DrivingBookingCancelledDomainEvent(
            Id, booking.Id, InstructorId, booking.StudentId, cancelledByUserId, reason, Time.StartUtc, utcNow));
    }

    private static Result ValidateTime(TimeInterval time, DateTime utcNow)
    {
        if (time.StartUtc <= utcNow)
            return Result.Failure(DomainErrors.DrivingSlot.StartInPast);

        return time.Duration > MaxDuration ? Result.Failure(DomainErrors.DrivingSlot.DurationTooLong) : Result.Success();
    }

    private static Result<(string? Student, string? Colleague)> ValidateNotes(string? studentNote, string? colleagueNote)
    {
        var studentResult = Guard.OptionalText(studentNote, MaxNoteLength, DomainErrors.DrivingSlot.NoteTooLong);
        if (studentResult.IsFailure)
            return Result.Failure<(string?, string?)>(studentResult.Error);

        var colleagueResult = Guard.OptionalText(colleagueNote, MaxNoteLength, DomainErrors.DrivingSlot.NoteTooLong);

        return colleagueResult.IsFailure
            ? Result.Failure<(string?, string?)>(colleagueResult.Error)
            : Result.Success((studentResult.Value, colleagueResult.Value));
    }

    private static Result<string> ValidateCancellation(Guid? userId, string? reason)
    {
        if (userId is { } id && id == Guid.Empty)
            return Result.Failure<string>(DomainErrors.DrivingSlot.UserIdEmpty);

        return Guard.RequiredText(reason, MaxReasonLength, DomainErrors.DrivingSlot.ReasonEmpty, DomainErrors.DrivingSlot.ReasonTooLong);
    }
}
