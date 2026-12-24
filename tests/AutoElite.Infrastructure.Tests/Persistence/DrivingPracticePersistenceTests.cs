using AutoElite.Application.Common.Authorization;
using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Persistence.Queries;
using AutoElite.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AutoElite.Infrastructure.Tests.Persistence;

public sealed class DrivingPracticePersistenceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly DateTime _day = new(2026, 4, 14, 0, 0, 0, DateTimeKind.Utc);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static DateTime Now => FixedClock.Default.UtcNow;

    private static TimeInterval Hours(int fromHour, int toHour) =>
        TimeInterval.Create(_day.AddHours(fromHour), _day.AddHours(toHour)).Value;

    private static WaitingListWish Wish(Guid? instructorId = null) => new(
        instructorId, [DayOfWeek.Monday, DayOfWeek.Friday], new TimeOnly(17, 0), new TimeOnly(21, 0),
        DateOnly.FromDateTime(Now).AddDays(14));

    private async Task SaveAsync(params object[] records)
    {
        await using var context = database.CreateContext();
        context.AddRange(records);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
    }

    /// <summary>An instructor with the role and a vehicle, and a student with an active contract.</summary>
    private async Task<Scene> SceneAsync()
    {
        var instructor = TrainingRecords.Person("Инструкторов");
        var student = TrainingRecords.Person("Водителев");
        var course = TrainingRecords.NewCourse();
        var contract = TrainingRecords.NewContract(TrainingRecords.Number(), student, course);
        var vehicle = Vehicle.Register(
                LicensePlate.Create("ВС" + string.Concat(Guid.NewGuid().ToString("N").Where(char.IsDigit).Take(8))).Value,
                "Lada", "Vesta", 2024, LicenseCategory.B, Transmission.Manual, null, Now)
            .Value;
        await SaveAsync(
            instructor, student, course, contract, vehicle, UserRoleAssignment.Create(instructor.Id, UserRole.DrivingInstructor).Value);

        return new Scene(instructor, student, contract, vehicle);
    }

    private static DrivingSlot Slot(Scene scene, TimeInterval time) =>
        DrivingSlot.Offer(scene.Instructor.Id, scene.Vehicle, LessonPlace.Unknown, time, Now).Value;

    [Fact]
    public async Task Save_Profile_KeepsTheInstructorTheChangesAndTheOpenSkills()
    {
        var scene = await SceneAsync();
        var profile = PracticeProfile.Create(scene.Contract);
        profile.ChooseInstructor(scene.Instructor.Id, scene.Student.Id, "Живу рядом", Now).IsSuccess.Should().BeTrue();
        profile.OpenSkills([BuiltInListItems.CityDriving.Id]);
        await SaveAsync(profile);

        await using var context = database.CreateContext();
        var loaded = await new PracticeProfileRepository(context).GetOfContractAsync(scene.Contract.Id, CancellationToken);
        var students = await new DrivingPracticeReader(context)
            .GetStudentsAsync(scene.Instructor.Id, DataScope.SchoolWide, Now, CancellationToken);

        loaded!.InstructorId.Should().Be(scene.Instructor.Id);
        loaded.InstructorChanges.Should().ContainSingle().Which.Reason.Should().Be("Живу рядом");
        loaded.OpenSkillIds.Should().Equal(BuiltInListItems.CityDriving.Id);
        var item = students.Should().ContainSingle().Which;
        item.StudentName.Should().Be("Водителев Иван Петрович");
        item.PlannedHours.Should().Be(56m);
        item.NextLessonUtc.Should().BeNull();
    }

    [Fact]
    public async Task Save_TypicalWeek_KeepsTheWindowsInOrder()
    {
        var scene = await SceneAsync();
        var week = TypicalWeek.Create(
                scene.Instructor.Id,
                90,
                scene.Vehicle,
                new LessonPlace(null, "У школы"),
                [WeeklyWindow.At(DayOfWeek.Sunday, new TimeOnly(10, 0)), WeeklyWindow.At(DayOfWeek.Monday, new TimeOnly(9, 30))],
                true)
            .Value;
        await SaveAsync(week);

        await using var context = database.CreateContext();
        var weeks = new TypicalWeekRepository(context);
        var loaded = await weeks.GetOfInstructorAsync(scene.Instructor.Id, CancellationToken);
        var opening = await weeks.GetOpeningAutomaticallyAsync(CancellationToken);

        loaded!.Windows.Should().Equal(
            WeeklyWindow.At(DayOfWeek.Monday, new TimeOnly(9, 30)), WeeklyWindow.At(DayOfWeek.Sunday, new TimeOnly(10, 0)));
        loaded.PlaceText.Should().Be("У школы");
        opening.Select(item => item.Id).Should().Contain(week.Id);
    }

    [Fact]
    public async Task WaitingList_KeepsTheWish_AndOneOpenPlaceForAContract()
    {
        var scene = await SceneAsync();
        var today = DateOnly.FromDateTime(Now);
        var first = WaitingListEntry.Join(scene.Contract, Wish(scene.Instructor.Id), today, Now).Value;
        await SaveAsync(first);

        await using (var context = database.CreateContext())
        {
            var loaded = await new WaitingListRepository(context).GetOpenOfContractAsync(scene.Contract.Id, CancellationToken);
            loaded!.Days.Should().BeEquivalentTo([DayOfWeek.Monday, DayOfWeek.Friday]);
            loaded.FromTime.Should().Be(new TimeOnly(17, 0));
            loaded.InstructorId.Should().Be(scene.Instructor.Id);
        }

        var save = () => SaveAsync(WaitingListEntry.Join(scene.Contract, Wish(), today, Now).Value);

        await save.Should().ThrowAsync<ConcurrencyConflictException>();
    }

    [Fact]
    public async Task HeldWindow_IsFreeOnlyForTheStudentItWaitsFor()
    {
        var scene = await SceneAsync();
        var slot = Slot(scene, Hours(9, 11));
        slot.HoldFor(scene.Student.Id, Now.AddMinutes(30), Now).IsSuccess.Should().BeTrue();
        await SaveAsync(slot);
        await using var context = database.CreateContext();
        var queries = new DrivingSlotQueries(context);
        var day = TimeInterval.Create(_day, _day.AddDays(1)).Value;

        Task<int> CountAsync(Guid studentId, DateTime now) => Count(queries, new(
            day, now, LicenseCategory.B, Transmission.Manual, scene.Instructor.Id, studentId));

        (await CountAsync(scene.Student.Id, Now)).Should().Be(1);
        (await CountAsync(Guid.CreateVersion7(), Now)).Should().Be(0);
        (await CountAsync(Guid.CreateVersion7(), Now.AddMinutes(31))).Should().Be(1);
    }

    [Fact]
    public async Task MovedSlot_TakesTheTimeOfItsBookingsAlong()
    {
        var scene = await SceneAsync();
        var slot = Slot(scene, Hours(9, 11));
        slot.Book(scene.Contract, Now).IsSuccess.Should().BeTrue();
        await SaveAsync(slot);

        await using (var context = database.CreateContext())
        {
            var tracked = await new DrivingSlotRepository(context).GetByIdAsync(slot.Id, CancellationToken);
            tracked!.Move(scene.Instructor.Id, scene.Vehicle, Hours(14, 16), scene.Instructor.Id, Now).IsSuccess.Should().BeTrue();
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await using var reader = database.CreateContext();
        var start = await reader.Database
            .SqlQuery<DateTime>($"SELECT slot_start_utc AS \"Value\" FROM driving_bookings WHERE driving_slot_id = {slot.Id}")
            .SingleAsync(CancellationToken);
        start.Should().Be(_day.AddHours(14));
    }

    [Fact]
    public async Task Reader_CountsWindowsTakenTimesAndColumns()
    {
        var scene = await SceneAsync();
        var free = Slot(scene, Hours(9, 11));
        var booked = Slot(scene, Hours(12, 14));
        booked.Book(scene.Contract, Now).IsSuccess.Should().BeTrue();
        var withdrawn = Slot(scene, Hours(15, 17));
        withdrawn.Withdraw(scene.Instructor.Id, "Дела", Now).IsSuccess.Should().BeTrue();
        await SaveAsync(free, booked, withdrawn);
        await using var context = database.CreateContext();
        var reader = new DrivingPracticeReader(context);

        var lessons = await reader.GetLessonsAsync(scene.Student.Id, CancellationToken);
        var hasWindow = await reader.HasFreeWindowAsync(
            scene.Instructor.Id, scene.Contract, _day, _day.AddDays(1), CancellationToken);
        var taken = await reader.GetTakenTimesAsync(
            scene.Instructor.Id, scene.Vehicle.Id, _day, _day.AddDays(1), CancellationToken);
        var takenVehicle = await reader.GetTakenTimesAsync(
            Guid.CreateVersion7(), scene.Vehicle.Id, _day, _day.AddDays(1), CancellationToken);
        var options = await reader.GetInstructorOptionsAsync(
            null, LicenseCategory.B, Transmission.Manual, _day, _day.AddDays(1), CancellationToken);
        var columns = await reader.GetScheduleColumnsAsync(DataScope.SchoolWide, CancellationToken);

        lessons.Should().ContainSingle().Which.Hours.Should().Be(2m);
        hasWindow.Should().BeTrue();
        taken.Should().HaveCount(3).And.ContainSingle(time => time.IsWithdrawn);
        takenVehicle.Should().HaveCount(2).And.OnlyContain(time => !time.IsOwnSlot);
        var option = options.Single(item => item.Id == scene.Instructor.Id);
        option.FreeWindows.Should().Be(1);
        option.NextFreeStartUtc.Should().Be(_day.AddHours(9));
        option.Vehicle.Should().Be("Lada Vesta");
        var column = columns.Instructors.Single(item => item.Id == scene.Instructor.Id);
        column.TeachesDriving.Should().BeTrue();
        column.VehicleId.Should().Be(scene.Vehicle.Id);
        columns.Vehicles.Should().Contain(item => item.Id == scene.Vehicle.Id);
        (await reader.HasTaughtAsync(scene.Contract.Id, scene.Instructor.Id, CancellationToken)).Should().BeTrue();
    }

    private static async Task<int> Count(DrivingSlotQueries queries, Application.DrivingSlots.AvailableDrivingSlotFilter filter) =>
        (await queries.GetAvailableAsync(filter, DataScope.SchoolWide, CancellationToken)).Count;

    private sealed record Scene(User Instructor, User Student, Contract Contract, Vehicle Vehicle);
}
