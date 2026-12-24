using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Staff;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>Reads the staff without tracking; a school's staff is small, so the list is read whole.</summary>
internal sealed class StaffQueries(AutoEliteDbContext dbContext) : IStaffQueries
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<StaffRow>> GetListAsync(
        StaffFilter filter, DataScope scope, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var users = UserQueries.Matching(Staff(), filter.Search);
        if (!scope.IsSchoolWide)
            users = users.Where(user => user.BranchId == null || scope.BranchIds.Contains(user.BranchId.Value));

        if (filter.Role is { } role)
        {
            users = users.Where(user => dbContext.Set<UserRoleAssignment>()
                .Any(assignment => assignment.UserId == user.Id && assignment.Role == role));
        }

        if (filter.BranchId is { } branchId)
            users = users.Where(user => user.BranchId == branchId);

        if (filter.IsActive is { } isActive)
            users = users.Where(user => user.IsActive == isActive);

        return await ReadAsync(users, utcNow, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<StaffRow?> GetAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        (await ReadAsync(Staff().Where(user => user.Id == userId), utcNow, cancellationToken)).SingleOrDefault();

    /// <inheritdoc />
    public async Task<IReadOnlyList<AbsenceRow>> GetAbsencesAsync(
        AbsenceFilter filter, DataScope scope, CancellationToken cancellationToken = default)
    {
        var absences = dbContext.Set<StaffAbsence>().AsNoTracking();
        if (!scope.IsSchoolWide)
        {
            absences = absences.Where(absence => dbContext.Set<User>().Any(user => user.Id == absence.UserId
                && (user.BranchId == null || scope.BranchIds.Contains(user.BranchId.Value))));
        }

        if (filter.From is { } from)
            absences = absences.Where(absence => absence.Until >= from);

        if (filter.Until is { } until)
            absences = absences.Where(absence => absence.From <= until);

        if (filter.UserId is { } userId)
            absences = absences.Where(absence => absence.UserId == userId);

        if (filter.OnlyRequested)
            absences = absences.Where(absence => absence.Status == AbsenceStatus.Requested);

        return await ReadAsync(absences, cancellationToken);
    }

    /// <inheritdoc />
    public Task<int> CountOpenTasksAsync(Guid userId, DateTime dueBeforeUtc, CancellationToken cancellationToken = default) =>
        dbContext.Set<StaffTask>().AsNoTracking()
            .CountAsync(
                task => task.AssigneeId == userId && task.Status != StaffTaskStatus.Done && task.DueAtUtc < dueBeforeUtc,
                cancellationToken);

    /// <inheritdoc />
    public async Task<InstructorWork> GetInstructorWorkAsync(
        Guid userId, DateTime recentSinceUtc, int reviewCount, CancellationToken cancellationToken = default)
    {
        var vehicles = await dbContext.Set<Vehicle>().AsNoTracking()
            .Where(vehicle => vehicle.InstructorId == userId && vehicle.IsActive)
            .OrderBy(vehicle => vehicle.Make)
            .ThenBy(vehicle => vehicle.Model)
            .ThenBy(vehicle => vehicle.Id)
            .Select(vehicle => new { vehicle.Id, vehicle.Make, vehicle.Model, vehicle.Plate })
            .ToListAsync(cancellationToken);
        var students = await dbContext.Set<Contract>().AsNoTracking()
            .CountAsync(
                contract => contract.Status == ContractStatus.Active
                    && dbContext.Set<PracticeProfile>().Any(profile => profile.ContractId == contract.Id && profile.InstructorId == userId),
                cancellationToken);
        var rated =
            from slot in dbContext.Set<DrivingSlot>().AsNoTracking()
            from booking in slot.Bookings
            where slot.InstructorId == userId && booking.StudentRating != null
            select new { booking.StudentId, booking.StudentRating, booking.StudentComment, slot.Time.StartUtc };
        var count = await rated.CountAsync(cancellationToken);
        var average = await rated.AverageAsync(row => (decimal?)row.StudentRating, cancellationToken);
        var recent = await rated.Where(row => row.StartUtc >= recentSinceUtc)
            .AverageAsync(row => (decimal?)row.StudentRating, cancellationToken);
        var reviews = await (
                from row in rated
                where row.StudentComment != null && row.StudentComment != string.Empty
                join student in dbContext.Set<User>() on row.StudentId equals student.Id
                orderby row.StartUtc descending
                select new
                {
                    student.FullName.LastName,
                    student.FullName.FirstName,
                    student.FullName.MiddleName,
                    row.StartUtc,
                    row.StudentRating,
                    row.StudentComment
                })
            .Take(reviewCount)
            .ToListAsync(cancellationToken);

        return new InstructorWork(
            vehicles.ConvertAll(vehicle => new InstructorVehicle(vehicle.Id, $"{vehicle.Make} {vehicle.Model}", vehicle.Plate.Value)),
            students,
            new InstructorRatings(
                Rounded(average),
                count,
                Rounded(recent),
                reviews.ConvertAll(row => new LessonReview(
                    PersonNames.Format(row.LastName, row.FirstName, row.MiddleName)!, row.StartUtc, row.StudentRating!.Value,
                    row.StudentComment!))));

        static decimal? Rounded(decimal? value) => value is { } number ? Math.Round(number, 1) : null;
    }

    private IQueryable<User> Staff() =>
        dbContext.Set<User>().AsNoTracking()
            .Where(user => dbContext.Set<UserRoleAssignment>()
                .Any(assignment => assignment.UserId == user.Id && assignment.Role != UserRole.Student));

    // The papers, absences and coming lessons are read whole rather than joined into every row.
    private async Task<List<StaffRow>> ReadAsync(IQueryable<User> users, DateTime utcNow, CancellationToken cancellationToken)
    {
        var people = await UserQueries.Rows(dbContext, users)
            .OrderBy(row => row.LastName)
            .ThenBy(row => row.FirstName)
            .ThenBy(row => row.MiddleName)
            .ThenBy(row => row.Id)
            .ToListAsync(cancellationToken);
        var ids = people.ConvertAll(person => person.Id);
        var papers = await dbContext.Set<StaffPaper>().AsNoTracking()
            .Where(paper => ids.Contains(paper.UserId))
            .ToListAsync(cancellationToken);
        var files = await OwnedFiles.CountAsync(
            dbContext, EntityKind.StaffPaper, papers.ConvertAll(paper => paper.Id), cancellationToken);
        var papersOf = papers.ToLookup(
            paper => paper.UserId, paper => new StaffPaperRow(paper, files.GetValueOrDefault(paper.Id)));
        var absencesOf = (await ReadAsync(
                dbContext.Set<StaffAbsence>().AsNoTracking().Where(absence => ids.Contains(absence.UserId)), cancellationToken))
            .ToLookup(row => row.Absence.UserId);
        var tasksOf = await dbContext.Set<StaffTask>().AsNoTracking()
            .Where(task => ids.Contains(task.AssigneeId) && task.Status != StaffTaskStatus.Done)
            .GroupBy(task => task.AssigneeId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Key, group => group.Count, cancellationToken);
        var startsOf = (await dbContext.Set<DrivingSlot>().AsNoTracking()
                .Where(slot => ids.Contains(slot.InstructorId)
                    && slot.Status == DrivingSlotStatus.Booked
                    && slot.Time.StartUtc > utcNow)
                .Select(slot => new { slot.InstructorId, slot.Time.StartUtc })
                .ToListAsync(cancellationToken))
            .ToLookup(slot => slot.InstructorId, slot => slot.StartUtc);

        return people.ConvertAll(person => new StaffRow(
            UserQueries.ToListItem(person),
            [.. papersOf[person.Id]],
            [.. absencesOf[person.Id]],
            tasksOf.GetValueOrDefault(person.Id),
            [.. startsOf[person.Id]]));
    }

    private async Task<List<AbsenceRow>> ReadAsync(IQueryable<StaffAbsence> absences, CancellationToken cancellationToken)
    {
        var rows = await (
                from absence in absences
                join user in dbContext.Set<User>() on absence.UserId equals user.Id
                join standIn in dbContext.Set<User>() on absence.StandInId equals (Guid?)standIn.Id into standIns
                from standIn in standIns.DefaultIfEmpty()
                orderby absence.From, absence.Id
                select new
                {
                    Absence = absence,
                    user.FullName.LastName,
                    user.FullName.FirstName,
                    user.FullName.MiddleName,
                    StandInLastName = standIn == null ? null : standIn.FullName.LastName,
                    StandInFirstName = standIn == null ? null : standIn.FullName.FirstName,
                    StandInMiddleName = standIn == null ? null : standIn.FullName.MiddleName
                })
            .ToListAsync(cancellationToken);

        return rows.ConvertAll(row => new AbsenceRow(
            row.Absence,
            PersonNames.Format(row.LastName, row.FirstName, row.MiddleName)!,
            PersonNames.Format(row.StandInLastName, row.StandInFirstName, row.StandInMiddleName)));
    }
}

/// <summary>Counts the files attached to records.</summary>
internal static class OwnedFiles
{
    /// <summary>Counts how many files are attached to each of the records.</summary>
    /// <param name="dbContext">The context.</param>
    /// <param name="kind">The kind of the records.</param>
    /// <param name="ownerIds">The records.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The numbers by record; records without files are left out.</returns>
    public static Task<Dictionary<Guid, int>> CountAsync(
        AutoEliteDbContext dbContext, EntityKind kind, List<Guid> ownerIds, CancellationToken cancellationToken) =>
        dbContext.Set<Document>().AsNoTracking()
            .Where(document => document.Owner.Kind == kind && ownerIds.Contains(document.Owner.Id) && !document.IsDeleted)
            .GroupBy(document => document.Owner.Id)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Key, group => group.Count, cancellationToken);
}
