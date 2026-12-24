using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Staff;
using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Persistence.Queries;
using AutoElite.Infrastructure.Persistence.Repositories;

namespace AutoElite.Infrastructure.Tests.Persistence;

public sealed class StaffPersistenceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly DateTime _now = FixedClock.Default.UtcNow;
    private static readonly DateOnly _today = DateOnly.FromDateTime(_now);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static UserRoleAssignment RoleOf(User user, UserRole role) => UserRoleAssignment.Create(user.Id, role).Value;

    private static StaffAbsence Absence(User user, int fromDay, int untilDay, bool needsApproval = false, Guid? standInId = null) =>
        StaffAbsence.Enter(
            user.Id, AbsenceKind.Vacation,
            new AbsencePlan(_today.AddDays(fromDay), _today.AddDays(untilDay), "Sea", standInId), needsApproval, user.Id).Value;

    private async Task SaveAsync(params object[] records)
    {
        await using var context = database.CreateContext();
        context.AddRange(records);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
    }

    [Fact]
    public async Task StaffList_LeavesOutStudentsAndCarriesPapersAndOpenAbsences()
    {
        var instructor = TrainingRecords.Person("Фролов");
        var student = TrainingRecords.Person("Фролов");
        await SaveAsync(
            instructor, student, RoleOf(instructor, UserRole.DrivingInstructor), RoleOf(student, UserRole.Student));
        await SaveAsync(
            StaffPaper.Add(
                instructor.Id, BuiltInListItems.DrivingLicence.Id, new PaperContent("99 11", null, _today.AddDays(20), null)).Value,
            Absence(instructor, 3, 5, needsApproval: true));
        await using var context = database.CreateContext();
        var queries = new StaffQueries(context);

        var rows = await queries.GetListAsync(new StaffFilter(null, null, null, null), DataScope.SchoolWide, _now, CancellationToken);

        rows.Should().NotContain(row => row.Person.Id == student.Id);
        var row = rows.Should().ContainSingle(item => item.Person.Id == instructor.Id).Which;
        row.Papers.Should().ContainSingle().Which.Paper.Number.Should().Be("99 11");
        row.Absences.Should().ContainSingle().Which.Absence.Status.Should().Be(AbsenceStatus.Requested);
        row.OpenTasks.Should().Be(0);
        row.BookedStartsUtc.Should().BeEmpty();
        (await queries.GetAsync(student.Id, _now, CancellationToken)).Should().BeNull();
    }

    [Fact]
    public async Task InstructorWork_CountsTheStudentsTheCarsAndTheRatings()
    {
        var instructor = TrainingRecords.Person("Лебедев");
        var student = TrainingRecords.Person("Комаров");
        var course = TrainingRecords.NewCourse();
        var contract = TrainingRecords.NewContract(TrainingRecords.Number(), student, course);
        var profile = PracticeProfile.Create(contract);
        profile.ChooseInstructor(instructor.Id, instructor.Id, null, _now).IsSuccess.Should().BeTrue();
        var vehicle = Vehicle.Register(
                LicensePlate.Create("ЕК" + string.Concat(Guid.NewGuid().ToString("N").Where(char.IsDigit).Take(8))).Value,
                "Lada", "Vesta", 2024, LicenseCategory.B, Transmission.Manual, null, _now)
            .Value;
        vehicle.AssignTo(instructor.Id).IsSuccess.Should().BeTrue();

        DrivingSlot Rated(int day, int rating, string? comment)
        {
            var start = _now.Date.AddDays(day).AddHours(9);
            var slot = DrivingSlot.Offer(
                instructor.Id, vehicle, LessonPlace.Unknown, TimeInterval.Create(start, start.AddHours(1)).Value, _now).Value;
            slot.Book(contract, _now).IsSuccess.Should().BeTrue();
            slot.Complete(contract, new LessonOutcome(1m, []), 10, start.AddHours(1)).IsSuccess.Should().BeTrue();
            slot.Rate(rating, comment, 2, start.AddHours(2)).IsSuccess.Should().BeTrue();

            return slot;
        }

        await SaveAsync(
            instructor, student, RoleOf(instructor, UserRole.DrivingInstructor), course, contract, profile, vehicle,
            Rated(2, 5, "Explains calmly"), Rated(40, 4, null), Rated(41, 3, "Was late"));
        await using var context = database.CreateContext();

        var work = await new StaffQueries(context).GetInstructorWorkAsync(instructor.Id, _now.AddDays(30), 5, CancellationToken);

        work.Vehicles.Should().ContainSingle().Which.Id.Should().Be(vehicle.Id);
        work.Students.Should().Be(1);
        work.Ratings.Should().BeEquivalentTo(new { Average = 4m, Count = 3, RecentAverage = 3.5m });
        work.Ratings!.Reviews.Select(review => review.Comment).Should().Equal("Was late", "Explains calmly");
    }

    [Fact]
    public async Task Absences_AreFoundByDaysAndOverlap()
    {
        var instructor = TrainingRecords.Person("Орлов");
        var standIn = TrainingRecords.Person("Соколов");
        await SaveAsync(instructor, standIn, RoleOf(instructor, UserRole.DrivingInstructor));
        var absence = Absence(instructor, 2, 4, standInId: standIn.Id);
        var asked = Absence(instructor, 10, 12, needsApproval: true);
        await SaveAsync(absence, asked);
        await using var context = database.CreateContext();
        var absences = new StaffAbsenceRepository(context);

        (await absences.GetAwayOnAsync(_today.AddDays(4), CancellationToken)).Should().Contain(instructor.Id);
        (await absences.GetAwayOnAsync(_today.AddDays(11), CancellationToken)).Should().NotContain(instructor.Id);
        (await absences.HasOverlapAsync(instructor.Id, _today.AddDays(4), _today.AddDays(6), null, CancellationToken)).Should().BeTrue();
        (await absences.HasOverlapAsync(instructor.Id, _today.AddDays(4), _today.AddDays(6), absence.Id, CancellationToken))
            .Should().BeFalse();
        (await absences.GetOpenOfUserAsync(instructor.Id, _today.AddDays(5), CancellationToken))
            .Should().ContainSingle().Which.Id.Should().Be(asked.Id);

        var rows = await new StaffQueries(context).GetAbsencesAsync(
            new AbsenceFilter(_today, _today.AddDays(5), instructor.Id, false), DataScope.SchoolWide, CancellationToken);
        rows.Should().ContainSingle().Which.StandInName.Should().StartWith("Соколов");
    }

    [Fact]
    public async Task Papers_EndingSoon_AreFoundForTheReminders()
    {
        var instructor = TrainingRecords.Person("Белов");
        await SaveAsync(instructor);
        var soon = StaffPaper.Add(
            instructor.Id, BuiltInListItems.DrivingLicence.Id, new PaperContent(null, null, _today.AddDays(5), null)).Value;
        var late = StaffPaper.Add(
            instructor.Id, BuiltInListItems.StaffMedicalCertificate.Id, new PaperContent(null, null, _today.AddDays(90), null)).Value;
        await SaveAsync(soon, late);
        await using var context = database.CreateContext();
        var papers = new StaffPaperRepository(context);

        var ending = await papers.GetEndingAsync(_today.AddDays(30), CancellationToken);

        ending.Where(paper => paper.UserId == instructor.Id).Should().ContainSingle().Which.Id.Should().Be(soon.Id);
        (await papers.GetOfKindAsync(instructor.Id, BuiltInListItems.StaffMedicalCertificate.Id, CancellationToken))
            .Should().ContainSingle().Which.Id.Should().Be(late.Id);
    }
}
