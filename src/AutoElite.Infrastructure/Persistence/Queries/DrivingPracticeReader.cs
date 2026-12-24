using AutoElite.Application.Common.Authorization;
using AutoElite.Application.DrivingPractice;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>EF Core implementation of <see cref="IDrivingPracticeReader"/>.</summary>
internal sealed class DrivingPracticeReader(AutoEliteDbContext dbContext) : IDrivingPracticeReader
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<StudentLessonTime>> GetLessonsAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        await (
                from slot in dbContext.Set<DrivingSlot>().AsNoTracking()
                from booking in slot.Bookings
                where booking.StudentId == studentId && booking.Status != DrivingBookingStatus.Cancelled
                select new StudentLessonTime(
                    booking.ContractId, slot.Time.StartUtc, slot.Time.EndUtc, booking.Status == DrivingBookingStatus.Active))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasFreeWindowAsync(
        Guid instructorId, Contract contract, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contract);
        var (studentId, category, transmission) = (contract.StudentId, contract.Category, contract.Transmission);

        return dbContext.Set<DrivingSlot>().AsNoTracking().AnyAsync(
            slot => slot.InstructorId == instructorId
                && slot.Status == DrivingSlotStatus.Available
                && slot.Time.StartUtc > fromUtc
                && slot.Time.StartUtc < toUtc
                && slot.Category == category
                && slot.Transmission == transmission
                && (slot.HeldForStudentId == null || slot.HeldForStudentId == studentId || slot.HeldUntilUtc <= fromUtc),
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TakenTime>> GetTakenTimesAsync(
        Guid instructorId, Guid vehicleId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        // A window another instructor withdrew leaves the vehicle free.
        var driving = await dbContext.Set<DrivingSlot>().AsNoTracking()
            .Where(slot => slot.Time.StartUtc < toUtc && fromUtc < slot.Time.EndUtc
                && (slot.InstructorId == instructorId
                    || (slot.VehicleId == vehicleId && slot.Status != DrivingSlotStatus.Withdrawn)))
            .Select(slot => new { slot.Time.StartUtc, slot.Time.EndUtc, slot.Status, slot.InstructorId })
            .ToListAsync(cancellationToken);
        var theory = await dbContext.Set<TheoryLesson>().AsNoTracking()
            .Where(lesson => lesson.InstructorId == instructorId
                && lesson.Status != TheoryLessonStatus.Cancelled
                && lesson.Time.StartUtc < toUtc && fromUtc < lesson.Time.EndUtc)
            .Select(lesson => new { lesson.Time.StartUtc, lesson.Time.EndUtc })
            .ToListAsync(cancellationToken);

        return
        [
            .. driving.Select(row => new TakenTime(
                TimeInterval.Create(row.StartUtc, row.EndUtc).Value,
                row.Status == DrivingSlotStatus.Withdrawn,
                row.InstructorId == instructorId)),
            .. theory.Select(row => new TakenTime(TimeInterval.Create(row.StartUtc, row.EndUtc).Value, false, false))
        ];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<InstructorOption>> GetInstructorOptionsAsync(
        Guid? branchId,
        LicenseCategory category,
        Transmission transmission,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var instructors = await Holders(UserRole.DrivingInstructor)
            .Where(user => branchId == null || user.BranchId == null || user.BranchId == branchId)
            .Select(user => new PersonRow(
                user.Id, user.FullName.LastName, user.FullName.FirstName, user.FullName.MiddleName, user.PhotoDocumentId))
            .ToListAsync(cancellationToken);
        List<Guid> ids = [.. instructors.Select(row => row.Id)];

        var windows = await dbContext.Set<DrivingSlot>().AsNoTracking()
            .Where(slot => ids.Contains(slot.InstructorId)
                && slot.Status == DrivingSlotStatus.Available
                && slot.Time.StartUtc > fromUtc
                && slot.Time.StartUtc < toUtc
                && slot.Category == category
                && slot.Transmission == transmission
                && (slot.HeldUntilUtc == null || slot.HeldUntilUtc <= fromUtc))
            .GroupBy(slot => slot.InstructorId)
            .Select(group => new { InstructorId = group.Key, Count = group.Count(), Next = group.Min(slot => slot.Time.StartUtc) })
            .ToDictionaryAsync(row => row.InstructorId, cancellationToken);
        var ratings = await (
                from slot in dbContext.Set<DrivingSlot>().AsNoTracking()
                from booking in slot.Bookings
                where ids.Contains(slot.InstructorId) && booking.StudentRating != null
                group booking.StudentRating by slot.InstructorId
                into rated
                select new { InstructorId = rated.Key, Count = rated.Count(), Average = rated.Average(rating => rating!.Value) })
            .ToDictionaryAsync(row => row.InstructorId, cancellationToken);
        var vehicles = await VehiclesOfAsync(ids, category, transmission, cancellationToken);

        return
        [
            .. instructors.Select(row =>
            {
                var rating = ratings.GetValueOrDefault(row.Id);
                var free = windows.GetValueOrDefault(row.Id);

                return new InstructorOption(
                    row.Id, row.Name, row.PhotoDocumentId, vehicles.GetValueOrDefault(row.Id)?.Name,
                    rating is null ? null : Math.Round((decimal)rating.Average, 1), rating?.Count ?? 0,
                    free?.Count ?? 0, free?.Next);
            })
        ];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PracticeStudentItem>> GetStudentsAsync(
        Guid? instructorId, DataScope scope, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var profiles = dbContext.Set<PracticeProfile>().AsNoTracking();
        var contracts = dbContext.Set<Contract>().AsNoTracking()
            .Where(contract => contract.Status == ContractStatus.Active
                && (instructorId == null
                    ? !profiles.Any(profile => profile.ContractId == contract.Id && profile.InstructorId != null)
                    : profiles.Any(profile => profile.ContractId == contract.Id && profile.InstructorId == instructorId)));
        if (!scope.IsSchoolWide)
        {
            contracts = contracts.Where(contract =>
                contract.BranchId == null || scope.BranchIds.Contains(contract.BranchId.Value));
        }

        var rows = await (
                from contract in contracts
                join student in dbContext.Set<User>() on contract.StudentId equals student.Id
                join course in dbContext.Set<Course>() on contract.CourseId equals course.Id
                orderby student.FullName.LastName, student.FullName.FirstName, contract.Id
                select new
                {
                    contract.Id,
                    contract.Number,
                    contract.Category,
                    contract.Transmission,
                    contract.CompletedPracticeHours,
                    course.PracticeHours,
                    ExtraHours = contract.Services.Where(line => line.Unit == ServiceUnit.Hour).Sum(line => line.Quantity),
                    Student = new PersonRow(
                        student.Id, student.FullName.LastName, student.FullName.FirstName, student.FullName.MiddleName,
                        student.PhotoDocumentId)
                })
            .ToListAsync(cancellationToken);
        List<Guid> ids = [.. rows.Select(row => row.Id)];
        var lessons = await (
                from slot in dbContext.Set<DrivingSlot>().AsNoTracking()
                from booking in slot.Bookings
                where ids.Contains(booking.ContractId)
                    && (booking.Status == DrivingBookingStatus.Completed || booking.Status == DrivingBookingStatus.Active)
                select new { booking.ContractId, booking.Status, slot.Time.StartUtc })
            .ToListAsync(cancellationToken);
        var lessonsOf = lessons.ToLookup(row => row.ContractId);

        return
        [
            .. rows.Select(row => new PracticeStudentItem(
                row.Id,
                row.Number,
                row.Student.Id,
                row.Student.Name,
                row.Student.PhotoDocumentId,
                row.Category,
                row.Transmission,
                row.PracticeHours + row.ExtraHours,
                row.CompletedPracticeHours,
                lessonsOf[row.Id]
                    .Where(lesson => lesson.Status == DrivingBookingStatus.Completed)
                    .Max(lesson => (DateTime?)lesson.StartUtc),
                lessonsOf[row.Id]
                    .Where(lesson => lesson.Status == DrivingBookingStatus.Active && lesson.StartUtc > utcNow)
                    .Min(lesson => (DateTime?)lesson.StartUtc)))
        ];
    }

    /// <inheritdoc />
    public async Task<ScheduleColumns> GetScheduleColumnsAsync(DataScope scope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var people = Holders(UserRole.DrivingInstructor, UserRole.TheoryInstructor);
        var cars = dbContext.Set<Vehicle>().AsNoTracking().Where(vehicle => vehicle.IsActive);
        if (!scope.IsSchoolWide)
        {
            people = people.Where(user => user.BranchId == null || scope.BranchIds.Contains(user.BranchId.Value));
            cars = cars.Where(vehicle => vehicle.BranchId == null || scope.BranchIds.Contains(vehicle.BranchId.Value));
        }

        var roles = dbContext.Set<UserRoleAssignment>().AsNoTracking();
        var rows = await people
            .Select(user => new
            {
                Person = new PersonRow(
                    user.Id, user.FullName.LastName, user.FullName.FirstName, user.FullName.MiddleName, user.PhotoDocumentId),
                user.BranchId,
                TeachesDriving = roles.Any(role => role.UserId == user.Id && role.Role == UserRole.DrivingInstructor),
                TeachesTheory = roles.Any(role => role.UserId == user.Id && role.Role == UserRole.TheoryInstructor)
            })
            .ToListAsync(cancellationToken);
        var vehiclesOf = await VehiclesOfAsync([.. rows.Select(row => row.Person.Id)], null, null, cancellationToken);
        var vehicles = await cars.OrderBy(vehicle => vehicle.Plate).ToListAsync(cancellationToken);

        return new ScheduleColumns(
            [
                .. rows
                    .Select(row =>
                    {
                        var vehicle = row.TeachesDriving ? vehiclesOf.GetValueOrDefault(row.Person.Id) : null;

                        return new ScheduleInstructor(
                            row.Person.Id, row.Person.Name, row.Person.PhotoDocumentId, row.BranchId, row.TeachesDriving,
                            row.TeachesTheory, vehicle?.Id, vehicle?.Name, vehicle?.Transmission);
                    })
                    .OrderByDescending(item => item.TeachesDriving)
                    .ThenBy(item => item.Name, StringComparer.CurrentCulture)
            ],
            [
                .. vehicles.Select(vehicle => new ScheduleVehicle(
                    vehicle.Id, vehicle.Plate.Value, NameOf(vehicle), vehicle.Category, vehicle.Transmission, vehicle.BranchId))
            ]);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, PersonItem>> GetPeopleAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
    {
        List<Guid> ids = [.. userIds];
        var rows = await dbContext.Set<User>().AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .Select(user => new PersonRow(
                user.Id, user.FullName.LastName, user.FullName.FirstName, user.FullName.MiddleName, user.PhotoDocumentId))
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(row => row.Id, row => new PersonItem(row.Id, row.Name, row.PhotoDocumentId));
    }

    /// <inheritdoc />
    public Task<bool> HasTaughtAsync(Guid contractId, Guid instructorId, CancellationToken cancellationToken = default) =>
        dbContext.Set<DrivingSlot>().AsNoTracking().AnyAsync(
            slot => slot.InstructorId == instructorId
                && slot.Bookings.Any(booking =>
                    booking.ContractId == contractId && booking.Status != DrivingBookingStatus.Cancelled),
            cancellationToken);

    private static string NameOf(Vehicle vehicle) => vehicle.Model is null ? vehicle.Make : $"{vehicle.Make} {vehicle.Model}";

    private IQueryable<User> Holders(params UserRole[] roles)
    {
        var assignments = dbContext.Set<UserRoleAssignment>().AsNoTracking();

        return dbContext.Set<User>().AsNoTracking()
            .Where(user => user.IsActive && assignments.Any(assignment => assignment.UserId == user.Id && roles.Contains(assignment.Role)));
    }

    /// <summary>
    /// The vehicle each instructor drives: the one of their typical week, or else of their latest window. With a category
    /// and a gearbox only vehicles that match are taken.
    /// </summary>
    private async Task<Dictionary<Guid, VehicleRow>> VehiclesOfAsync(
        List<Guid> instructorIds, LicenseCategory? category, Transmission? transmission, CancellationToken cancellationToken)
    {
        var weekly = await dbContext.Set<TypicalWeek>().AsNoTracking()
            .Where(week => instructorIds.Contains(week.InstructorId))
            .Select(week => new { week.InstructorId, week.VehicleId })
            .ToListAsync(cancellationToken);
        var latest = await dbContext.Set<DrivingSlot>().AsNoTracking()
            .Where(slot => instructorIds.Contains(slot.InstructorId)
                && slot.Status != DrivingSlotStatus.Withdrawn
                && (category == null || slot.Category == category)
                && (transmission == null || slot.Transmission == transmission))
            .GroupBy(slot => new { slot.InstructorId, slot.VehicleId })
            .Select(group => new { group.Key.InstructorId, group.Key.VehicleId, Last = group.Max(slot => slot.Time.StartUtc) })
            .ToListAsync(cancellationToken);
        List<Guid> vehicleIds = [.. weekly.Select(row => row.VehicleId).Union(latest.Select(row => row.VehicleId))];
        var vehicles = await dbContext.Set<Vehicle>().AsNoTracking()
            .Where(vehicle => vehicleIds.Contains(vehicle.Id)
                && (category == null || vehicle.Category == category)
                && (transmission == null || vehicle.Transmission == transmission))
            .ToDictionaryAsync(vehicle => vehicle.Id, cancellationToken);

        var result = new Dictionary<Guid, VehicleRow>();
        foreach (var (instructorId, vehicleId) in weekly.Select(row => (row.InstructorId, row.VehicleId))
            .Concat(latest.OrderByDescending(row => row.Last).Select(row => (row.InstructorId, row.VehicleId))))
        {
            if (vehicles.TryGetValue(vehicleId, out var vehicle))
                result.TryAdd(instructorId, new VehicleRow(vehicle.Id, NameOf(vehicle), vehicle.Transmission));
        }

        return result;
    }

    private sealed record VehicleRow(Guid Id, string Name, Transmission Transmission);

    /// <summary>A person whose name is put together in memory.</summary>
    private sealed record PersonRow(Guid Id, string LastName, string FirstName, string? MiddleName, Guid? PhotoDocumentId)
    {
        /// <summary>Gets the full name.</summary>
        public string Name => PersonNames.Format(LastName, FirstName, MiddleName)!;
    }
}
