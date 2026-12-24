using System.Globalization;
using System.Linq.Expressions;
using AutoElite.Application.Common.Authorization;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Lists;
using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Persistence.Configurations;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>
/// Reads driving slots with their instructor, vehicle, place and bookings, without tracking. A slot belongs to
/// the branch of its vehicle, and a slot with a shared vehicle is in every scope.
/// </summary>
internal sealed class DrivingSlotQueries(AutoEliteDbContext dbContext) : IDrivingSlotQueries
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<DrivingScheduleItem>> GetScheduleAsync(
        DrivingScheduleFilter filter, DataScope scope, CancellationToken cancellationToken = default)
    {
        var rows = InScope(Overlapping(Rows(), filter.Period), scope);
        if (filter.InstructorId is { } instructorId)
            rows = rows.Where(row => row.InstructorId == instructorId);

        if (filter.Status is { } status)
            rows = rows.Where(row => row.Status == status);

        var slots = await Earliest(rows).ToListAsync(cancellationToken);
        var bookings = await BookingsAsync(
            [.. slots.Select(slot => slot.Id)], booking => booking.Status != DrivingBookingStatus.Cancelled, cancellationToken);

        return
        [
            .. slots.Select(slot => new DrivingScheduleItem(ToItem(slot), bookings.GetValueOrDefault(slot.Id)?.Single()))
        ];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DrivingSlotItem>> GetAvailableAsync(
        AvailableDrivingSlotFilter filter, DataScope scope, CancellationToken cancellationToken = default)
    {
        var rows = InScope(Overlapping(Rows(), filter.Period), scope)
            .Where(row => row.Status == DrivingSlotStatus.Available
                && row.StartUtc > filter.StartsAfterUtc
                && row.Category == filter.Category
                && row.Transmission == filter.Transmission
                && (row.HeldForStudentId == null
                    || row.HeldForStudentId == filter.StudentId
                    || row.HeldUntilUtc <= filter.StartsAfterUtc));
        if (filter.InstructorId is { } instructorId)
            rows = rows.Where(row => row.InstructorId == instructorId);

        var slots = await Earliest(rows).ToListAsync(cancellationToken);

        return [.. slots.Select(ToItem)];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<StudentDrivingLessonItem>> GetOfStudentAsync(
        Guid studentId, TimeInterval period, CancellationToken cancellationToken = default)
    {
        var bookingsOfStudent = dbContext.Set<DrivingBooking>();
        var slots = await Earliest(Overlapping(Rows(), period)
                .Where(row => bookingsOfStudent.Any(booking =>
                    EF.Property<Guid>(booking, DrivingSlotConfiguration.SlotKey) == row.Id && booking.StudentId == studentId)))
            .ToListAsync(cancellationToken);
        var bookings = await BookingsAsync(
            [.. slots.Select(slot => slot.Id)], booking => booking.StudentId == studentId, cancellationToken);

        return
        [
            .. slots.SelectMany(slot =>
                bookings[slot.Id].Select(booking => new StudentDrivingLessonItem(ToItem(slot), booking)))
        ];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<StudentDrivingLessonItem>> GetOfContractAsync(
        Guid contractId, CancellationToken cancellationToken = default)
    {
        var ofContract = dbContext.Set<DrivingBooking>();
        var slots = await Rows()
            .Where(row => ofContract.Any(booking =>
                EF.Property<Guid>(booking, DrivingSlotConfiguration.SlotKey) == row.Id && booking.ContractId == contractId))
            .OrderByDescending(row => row.StartUtc)
            .ThenBy(row => row.Id)
            .ToListAsync(cancellationToken);
        var bookings = await BookingsAsync(
            [.. slots.Select(slot => slot.Id)], booking => booking.ContractId == contractId, cancellationToken);

        return
        [
            .. slots.SelectMany(slot =>
                bookings[slot.Id].Select(booking => new StudentDrivingLessonItem(ToItem(slot), booking)))
        ];
    }

    /// <inheritdoc />
    public async Task<DrivingSlotDetails?> GetDetailsAsync(Guid slotId, CancellationToken cancellationToken = default)
    {
        var slot = await Rows().FirstOrDefaultAsync(row => row.Id == slotId, cancellationToken);
        if (slot is null)
            return null;

        var bookings = await BookingsAsync([slotId], _ => true, cancellationToken);

        return new DrivingSlotDetails(ToItem(slot), bookings.GetValueOrDefault(slotId) ?? []);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DrivingScheduleItem>> GetBookedAfterAsync(
        DateTime afterUtc, DataScope scope, CancellationToken cancellationToken = default)
    {
        var slots = await Earliest(InScope(Rows(), scope)
                .Where(row => row.Status == DrivingSlotStatus.Booked && row.StartUtc > afterUtc))
            .ToListAsync(cancellationToken);
        var bookings = await BookingsAsync(
            [.. slots.Select(slot => slot.Id)], booking => booking.Status != DrivingBookingStatus.Cancelled, cancellationToken);

        return [.. slots.Select(slot => new DrivingScheduleItem(ToItem(slot), bookings.GetValueOrDefault(slot.Id)?.Single()))];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> GetBusyVehicleIdsAsync(TimeInterval time, CancellationToken cancellationToken = default) =>
        await TakenAt(time).Select(slot => slot.VehicleId).Distinct().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> GetBusyInstructorIdsAsync(TimeInterval time, CancellationToken cancellationToken = default) =>
        await TakenAt(time).Select(slot => slot.InstructorId).Distinct().ToListAsync(cancellationToken);

    private IQueryable<DrivingSlot> TakenAt(TimeInterval time) =>
        dbContext.Set<DrivingSlot>().AsNoTracking()
            .Where(slot => slot.Status != DrivingSlotStatus.Withdrawn
                && slot.Time.StartUtc < time.EndUtc
                && time.StartUtc < slot.Time.EndUtc);

    private static IQueryable<SlotRow> Overlapping(IQueryable<SlotRow> rows, TimeInterval period) =>
        rows.Where(row => row.StartUtc < period.EndUtc && period.StartUtc < row.EndUtc);

    private static IQueryable<SlotRow> InScope(IQueryable<SlotRow> rows, DataScope scope) =>
        scope.IsSchoolWide ? rows : rows.Where(row => row.BranchId == null || scope.BranchIds.Contains(row.BranchId.Value));

    private static IQueryable<SlotRow> Earliest(IQueryable<SlotRow> rows) =>
        rows.OrderBy(row => row.StartUtc).ThenBy(row => row.Id);

    /// <summary>Reads the bookings of the slots that pass the condition, by slot, in the order they were made.</summary>
    private async Task<Dictionary<Guid, List<DrivingBookingItem>>> BookingsAsync(
        List<Guid> slotIds,
        Expression<Func<DrivingBooking, bool>> condition,
        CancellationToken cancellationToken)
    {
        if (slotIds.Count == 0)
            return new Dictionary<Guid, List<DrivingBookingItem>>();

        var rows = await (
                from booking in dbContext.Set<DrivingBooking>().AsNoTracking().Where(condition)
                join contract in dbContext.Set<Contract>() on booking.ContractId equals contract.Id
                join student in dbContext.Set<User>() on booking.StudentId equals student.Id
                where slotIds.Contains(EF.Property<Guid>(booking, DrivingSlotConfiguration.SlotKey))
                orderby booking.BookedAtUtc, booking.Id
                select new
                {
                    SlotId = EF.Property<Guid>(booking, DrivingSlotConfiguration.SlotKey),
                    Booking = booking,
                    contract.Number,
                    student.FullName.LastName,
                    student.FullName.FirstName,
                    student.FullName.MiddleName,
                    student.PhotoDocumentId,
                    // A charge that was taken back is no longer on the contract and has no name here.
                    ChargedService = contract.Services
                        .Where(line => line.Id == booking.ChargedServiceLineId)
                        .Select(line => line.Name)
                        .FirstOrDefault()
                })
            .ToListAsync(cancellationToken);
        var skillNames = await SkillNamesAsync(cancellationToken);

        return rows
            .GroupBy(row => row.SlotId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => ToItem(
                        row.Booking, row.Number, PersonNames.Format(row.LastName, row.FirstName, row.MiddleName)!,
                        row.PhotoDocumentId, row.ChargedService, skillNames))
                    .ToList());
    }

    private static DrivingBookingItem ToItem(
        DrivingBooking booking,
        string contractNumber,
        string studentName,
        Guid? studentPhotoDocumentId,
        string? chargedService,
        IReadOnlyDictionary<Guid, string> skillNames) =>
        new(
            booking.Id, booking.ContractId, contractNumber, booking.StudentId, studentName, studentPhotoDocumentId,
            booking.Status,
            booking.BookedAtUtc, booking.BookedByUserId is { } bookedBy && bookedBy != booking.StudentId, booking.BookingComment,
            booking.CancelledAtUtc, booking.CancelledByUserId, booking.CancellationReason, booking.IsLateCancellation,
            booking.BurnedHours, chargedService, booking.ForgivenAtUtc, booking.ForgivenessReason, booking.ActualHours,
            [
                .. booking.SkillGrades.Select(grade => new SkillGradeItem(
                    grade.SkillId, skillNames.GetValueOrDefault(grade.SkillId) ?? string.Empty, grade.Grade))
            ],
            booking.AverageGrade, booking.InstructorNote, booking.ColleagueNote, booking.OdometerKm, booking.CompletedAtUtc,
            booking.StudentRating, booking.StudentComment);

    /// <summary>The names of the skills in the reader's language.</summary>
    private async Task<Dictionary<Guid, string>> SkillNamesAsync(CancellationToken cancellationToken)
    {
        var culture = CultureInfo.CurrentUICulture;
        var skills = await dbContext.Set<ListItem>().AsNoTracking()
            .Where(item => item.List == SchoolList.DrivingSkills)
            .ToListAsync(cancellationToken);

        return skills.ToDictionary(skill => skill.Id, skill => ListItemName.Of(skill).In(culture));
    }

    private static DrivingSlotItem ToItem(SlotRow row) =>
        new(
            row.Id, row.InstructorId,
            PersonNames.Format(row.InstructorLastName, row.InstructorFirstName, row.InstructorMiddleName)!,
            row.InstructorPhotoDocumentId,
            row.VehicleId, row.VehiclePlate.Value,
            row.VehicleModel is null ? row.VehicleMake : $"{row.VehicleMake} {row.VehicleModel}",
            row.Category, row.Transmission, row.BranchId, row.PlaceId, row.PlaceName,
            row.PlaceCity is null ? null : $"{row.PlaceCity}, {row.PlaceStreet}",
            row.PlaceMapLink, row.StartUtc, row.EndUtc, row.Status, row.HeldForStudentId, row.HeldUntilUtc);

    private IQueryable<SlotRow> Rows() =>
        from slot in dbContext.Set<DrivingSlot>().AsNoTracking()
        join instructor in dbContext.Set<User>() on slot.InstructorId equals instructor.Id
        join vehicle in dbContext.Set<Vehicle>() on slot.VehicleId equals vehicle.Id
        join place in dbContext.Set<Place>() on slot.PlaceId equals (Guid?)place.Id into places
        from place in places.DefaultIfEmpty()
        select new SlotRow
        {
            Id = slot.Id,
            InstructorId = slot.InstructorId,
            InstructorLastName = instructor.FullName.LastName,
            InstructorFirstName = instructor.FullName.FirstName,
            InstructorMiddleName = instructor.FullName.MiddleName,
            InstructorPhotoDocumentId = instructor.PhotoDocumentId,
            VehicleId = slot.VehicleId,
            VehiclePlate = vehicle.Plate,
            VehicleMake = vehicle.Make,
            VehicleModel = vehicle.Model,
            Category = slot.Category,
            Transmission = slot.Transmission,
            BranchId = vehicle.BranchId,
            PlaceId = slot.PlaceId,
            PlaceName = place == null ? slot.PlaceText : place.Name,
            PlaceCity = place == null ? null : place.Address.City,
            PlaceStreet = place == null ? null : place.Address.Street,
            PlaceMapLink = place == null ? null : place.MapLink,
            StartUtc = slot.Time.StartUtc,
            EndUtc = slot.Time.EndUtc,
            Status = slot.Status,
            HeldForStudentId = slot.HeldForStudentId,
            HeldUntilUtc = slot.HeldUntilUtc
        };

    /// <summary>The columns of a slot that the read models are built from.</summary>
    private sealed class SlotRow
    {
        public Guid Id { get; init; }

        public Guid InstructorId { get; init; }

        public string InstructorLastName { get; init; } = null!;

        public string InstructorFirstName { get; init; } = null!;

        public string? InstructorMiddleName { get; init; }

        public Guid? InstructorPhotoDocumentId { get; init; }

        public Guid VehicleId { get; init; }

        public LicensePlate VehiclePlate { get; init; } = null!;

        public string VehicleMake { get; init; } = null!;

        public string? VehicleModel { get; init; }

        public LicenseCategory Category { get; init; }

        public Transmission Transmission { get; init; }

        public Guid? BranchId { get; init; }

        public Guid? PlaceId { get; init; }

        public string? PlaceName { get; init; }

        public string? PlaceCity { get; init; }

        public string? PlaceStreet { get; init; }

        public string? PlaceMapLink { get; init; }

        public DateTime StartUtc { get; init; }

        public DateTime EndUtc { get; init; }

        public DrivingSlotStatus Status { get; init; }

        public Guid? HeldForStudentId { get; init; }

        public DateTime? HeldUntilUtc { get; init; }
    }
}
