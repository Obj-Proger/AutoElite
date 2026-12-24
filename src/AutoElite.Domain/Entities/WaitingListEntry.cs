using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A student's place in the waiting list for driving windows: with whom, on which days, at what time and until when they
/// are ready to wait, and the window held for them now, if any.
/// </summary>
/// <remarks>
/// A window is offered to one student at a time and held for them for a while; a declined or missed offer moves on to
/// the next student and is not repeated. A contract has at most one open entry, which a unique index keeps.
/// </remarks>
public sealed class WaitingListEntry : AuditableEntity
{
    /// <summary>The longest time a student may wait, in days.</summary>
    public const int MaxWaitDays = 90;

    // Not read-only, so that the persistence layer can load the stored values into it.
    private List<Guid> _passedSlotIds = [];

    /// <summary>Gets the identifier of the contract.</summary>
    public Guid ContractId { get; private set; }

    /// <summary>Gets the identifier of the student, copied from the contract.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Gets the instructor the student waits for, or <see langword="null"/> for any suitable one.</summary>
    public Guid? InstructorId { get; private set; }

    /// <summary>Gets the days of the week as bits: 1 for Sunday, 2 for Monday and so on, as <see cref="DayOfWeek"/>.</summary>
    public int DayMask { get; private set; }

    /// <summary>Gets the earliest local time a lesson may start.</summary>
    public TimeOnly FromTime { get; private set; }

    /// <summary>Gets the latest local time a lesson may end.</summary>
    public TimeOnly ToTime { get; private set; }

    /// <summary>Gets the last day the student is ready to wait for.</summary>
    public DateOnly UntilDate { get; private set; }

    /// <summary>Gets when the student joined the list, in UTC; the earlier, the closer to the head of the queue.</summary>
    public DateTime JoinedAtUtc { get; private set; }

    /// <summary>Gets the state of the entry.</summary>
    public WaitingListStatus Status { get; private set; }

    /// <summary>Gets the window held for the student now, if any.</summary>
    public Guid? OfferedSlotId { get; private set; }

    /// <summary>Gets until when the window is held for the student, in UTC.</summary>
    public DateTime? OfferExpiresAtUtc { get; private set; }

    /// <summary>Gets the windows offered before, which are not offered again.</summary>
    public IReadOnlyList<Guid> PassedSlotIds => _passedSlotIds.AsReadOnly();

    /// <summary>Gets the days of the week, from Monday.</summary>
    public IReadOnlyList<DayOfWeek> Days =>
    [
        .. Enum.GetValues<DayOfWeek>()
            .Where(day => (DayMask & (1 << (int)day)) != 0)
            .OrderBy(day => ((int)day + 6) % 7)
    ];

    private WaitingListEntry(Guid id, Guid contractId, Guid studentId, DateTime joinedAtUtc) : base(id)
    {
        ContractId = contractId;
        StudentId = studentId;
        JoinedAtUtc = joinedAtUtc;
        Status = WaitingListStatus.Waiting;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private WaitingListEntry()
    {
    }

    /// <summary>Puts a student into the list.</summary>
    /// <param name="contract">The contract; it must be active.</param>
    /// <param name="wish">What window the student waits for.</param>
    /// <param name="today">The local day now.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The entry, or the first validation failure.</returns>
    public static Result<WaitingListEntry> Join(Contract contract, WaitingListWish wish, DateOnly today, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(contract);

        if (contract.Status != ContractStatus.Active)
            return Result.Failure<WaitingListEntry>(DomainErrors.DrivingSlot.ContractNotActive);

        var entry = new WaitingListEntry(Guid.CreateVersion7(), contract.Id, contract.StudentId, utcNow);
        var result = entry.Change(wish, today);

        return result.IsSuccess ? entry : Result.Failure<WaitingListEntry>(result.Error);
    }

    /// <summary>Changes what window the student waits for; the place in the queue stays.</summary>
    /// <param name="wish">What window the student waits for.</param>
    /// <param name="today">The local day now.</param>
    /// <returns>A failure if the student no longer waits or a value is not valid.</returns>
    public Result Change(WaitingListWish wish, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(wish);

        if (Status != WaitingListStatus.Waiting)
            return Result.Failure(DomainErrors.WaitingList.NotWaiting);

        if (wish.InstructorId == Guid.Empty)
            return Result.Failure(DomainErrors.DrivingSlot.InstructorIdEmpty);

        if (wish.Days.Count == 0 || wish.Days.Any(day => !Enum.IsDefined(day)))
            return Result.Failure(DomainErrors.WaitingList.DaysEmpty);

        if (wish.ToTime <= wish.FromTime)
            return Result.Failure(DomainErrors.WaitingList.TimeNotValid);

        if (wish.UntilDate < today || wish.UntilDate > today.AddDays(MaxWaitDays))
            return Result.Failure(DomainErrors.WaitingList.UntilDateOutOfRange);

        InstructorId = wish.InstructorId;
        DayMask = wish.Days.Aggregate(0, (bits, day) => bits | (1 << (int)day));
        FromTime = wish.FromTime;
        ToTime = wish.ToTime;
        UntilDate = wish.UntilDate;

        return Result.Success();
    }

    /// <summary>Tells whether a window is one the student waits for.</summary>
    /// <param name="slotInstructorId">The instructor of the window.</param>
    /// <param name="localStart">The local start of the window.</param>
    /// <param name="localEnd">The local end of the window.</param>
    /// <returns><see langword="true"/> if the window suits the student.</returns>
    public bool Suits(Guid slotInstructorId, DateTime localStart, DateTime localEnd) =>
        Status == WaitingListStatus.Waiting
        && (InstructorId is null || InstructorId == slotInstructorId)
        && (DayMask & (1 << (int)localStart.DayOfWeek)) != 0
        && localStart.Date == localEnd.Date
        && TimeOnly.FromDateTime(localStart) >= FromTime
        && TimeOnly.FromDateTime(localEnd) <= ToTime
        && DateOnly.FromDateTime(localStart) <= UntilDate;

    /// <summary>Leaves a window out of the ones offered to the student, such as one whose booking they cancelled.</summary>
    /// <param name="slotId">The window.</param>
    public void Skip(Guid slotId)
    {
        if (Status == WaitingListStatus.Waiting && !WasOffered(slotId))
            _passedSlotIds.Add(slotId);
    }

    /// <summary>Tells whether a window was offered to the student before.</summary>
    /// <param name="slotId">The window.</param>
    /// <returns><see langword="true"/> if the window was offered.</returns>
    public bool WasOffered(Guid slotId) => OfferedSlotId == slotId || _passedSlotIds.Contains(slotId);

    /// <summary>Holds a window for the student and raises <see cref="DrivingWindowOfferedDomainEvent"/>.</summary>
    /// <param name="slot">The free window; it is held for the student.</param>
    /// <param name="holdUntilUtc">Until when the window is held, in UTC.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the student no longer waits, thinks about another window or the window is not free.</returns>
    public Result Offer(DrivingSlot slot, DateTime holdUntilUtc, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(slot);

        if (Status != WaitingListStatus.Waiting || OfferedSlotId is not null)
            return Result.Failure(DomainErrors.WaitingList.NotWaiting);

        var holdResult = slot.HoldFor(StudentId, holdUntilUtc, utcNow);
        if (holdResult.IsFailure)
            return holdResult;

        OfferedSlotId = slot.Id;
        OfferExpiresAtUtc = holdUntilUtc;
        RaiseDomainEvent(new DrivingWindowOfferedDomainEvent(
            Id, slot.Id, StudentId, ContractId, slot.InstructorId, slot.Time.StartUtc, holdUntilUtc, utcNow));

        return Result.Success();
    }

    /// <summary>
    /// Tells the student about a window that starts soon and is open to everyone waiting, and raises
    /// <see cref="DrivingWindowOfferedDomainEvent"/>.
    /// </summary>
    /// <param name="slot">The free window.</param>
    /// <param name="utcNow">The current UTC time.</param>
    public void Announce(DrivingSlot slot, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(slot);

        if (Status != WaitingListStatus.Waiting || WasOffered(slot.Id))
            return;

        _passedSlotIds.Add(slot.Id);
        RaiseDomainEvent(new DrivingWindowOfferedDomainEvent(
            Id, slot.Id, StudentId, ContractId, slot.InstructorId, slot.Time.StartUtc, null, utcNow));
    }

    /// <summary>Gives up the window held for the student: they declined it or did not answer in time.</summary>
    /// <returns>A failure if no window is held.</returns>
    public Result PassOffer()
    {
        if (OfferedSlotId is not { } slotId)
            return Result.Failure(DomainErrors.WaitingList.NoOffer);

        _passedSlotIds.Add(slotId);
        OfferedSlotId = null;
        OfferExpiresAtUtc = null;

        return Result.Success();
    }

    /// <summary>Closes the entry: the student booked a window they waited for.</summary>
    public void MarkBooked() => Close(WaitingListStatus.Booked);

    /// <summary>Takes the student out of the list.</summary>
    /// <returns>A failure if the student no longer waits.</returns>
    public Result Leave()
    {
        if (Status != WaitingListStatus.Waiting)
            return Result.Failure(DomainErrors.WaitingList.NotWaiting);

        Close(WaitingListStatus.Left);

        return Result.Success();
    }

    /// <summary>Closes the entry whose last day has passed.</summary>
    public void Expire() => Close(WaitingListStatus.Expired);

    private void Close(WaitingListStatus status)
    {
        if (Status != WaitingListStatus.Waiting)
            return;

        Status = status;
        OfferedSlotId = null;
        OfferExpiresAtUtc = null;
    }
}

/// <summary>What driving window a student waits for.</summary>
/// <param name="InstructorId">The instructor, or <see langword="null"/> for any suitable one.</param>
/// <param name="Days">The days of the week; at least one.</param>
/// <param name="FromTime">The earliest local time a lesson may start.</param>
/// <param name="ToTime">The latest local time a lesson may end.</param>
/// <param name="UntilDate">The last day the student is ready to wait for.</param>
public sealed record WaitingListWish(
    Guid? InstructorId, IReadOnlyCollection<DayOfWeek> Days, TimeOnly FromTime, TimeOnly ToTime, DateOnly UntilDate);
