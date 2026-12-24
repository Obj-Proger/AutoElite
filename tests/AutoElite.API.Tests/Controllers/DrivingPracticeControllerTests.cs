using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.API.Tests.Controllers;

/// <summary>The driving practice of a contract: the own instructor, the limits, the waiting list and the typical week.</summary>
[Collection(nameof(ApiCollection))]
public sealed class DrivingPracticeControllerTests(ApiFactory api)
{
    private static readonly DateOnly _contractStart = new(2026, 10, 1);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static async Task<Guid> CreateVehicleAsync(HttpClient admin) =>
        await admin.CreateAsync("/api/v1/vehicles", new
        {
            Plate = "P" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            Make = "Lada",
            Model = "Vesta",
            Year = 2023,
            Category = LicenseCategory.B,
            Transmission = Transmission.Manual
        });

    private static async Task<Guid> DrawUpContractAsync(HttpClient admin, Guid studentId)
    {
        var courseId = await admin.CreateAsync("/api/v1/courses", new
        {
            Name = $"Категория B {Guid.NewGuid():N}",
            Category = LicenseCategory.B,
            PriceAmount = 45000m,
            TheoryHours = 134,
            PracticeHours = 56
        });

        return await admin.CreateAsync("/api/v1/contracts", new
        {
            StudentId = studentId,
            CourseId = courseId,
            Transmission = Transmission.Manual,
            StartDate = _contractStart,
            EndDate = _contractStart.AddMonths(6)
        });
    }

    [Fact]
    public async Task Student_ChoosesAnInstructor_BooksWithinTheLimits_AndWaitsForAWindow()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var (instructor, instructorUser) = await api.SignInAsync(UserRole.DrivingInstructor);
        using var instructorClient = instructor;
        var (student, studentUser) = await api.SignInAsync(UserRole.Student);
        using var studentClient = student;
        var vehicleId = await CreateVehicleAsync(admin);
        var contractId = await DrawUpContractAsync(admin, studentUser.UserId);
        var practice = $"/api/v1/driving-practice/contracts/{contractId}";
        var start = DateTime.UtcNow.Date.AddDays(3).AddHours(10);
        var slotId = await instructor.CreateAsync("/api/v1/driving-slots", new
        {
            VehicleId = vehicleId,
            StartUtc = start,
            EndUtc = start.AddHours(2),
            PlaceText = "У метро"
        });

        using var chosen = await student.SendJsonAsync(
            HttpMethod.Put, $"{practice}/instructor", new { InstructorId = instructorUser.UserId, Reason = "Живу рядом" });
        var options = await student.GetJsonAsync($"{practice}/instructor-options");
        using var booked = await student.SendJsonAsync(
            HttpMethod.Post, $"/api/v1/driving-slots/{slotId}/book", new { ContractId = contractId });
        using var waiting = await student.SendJsonAsync(HttpMethod.Put, $"{practice}/waiting-list", new
        {
            InstructorId = instructorUser.UserId,
            Days = new[] { DayOfWeek.Monday.ToString(), DayOfWeek.Friday.ToString() },
            FromTime = "17:00:00",
            ToTime = "21:00:00",
            UntilDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10)
        });
        var own = await student.GetJsonAsync(practice);
        var seenByStaff = await admin.GetJsonAsync(practice);
        var myStudents = await instructor.GetJsonAsync("/api/v1/driving-practice/students?withoutInstructor=false");

        chosen.StatusCode.Should().Be(HttpStatusCode.NoContent);
        options.EnumerateArray().Select(option => option.GetProperty("id").GetGuid()).Should().Contain(instructorUser.UserId);
        booked.StatusCode.Should().Be(HttpStatusCode.NoContent);
        waiting.StatusCode.Should().Be(HttpStatusCode.NoContent);
        own.GetProperty("ownInstructor").GetProperty("id").GetGuid().Should().Be(instructorUser.UserId);
        own.GetProperty("activeBookings").GetInt32().Should().Be(1);
        own.GetProperty("hours").GetProperty("booked").GetDecimal().Should().Be(2m);
        own.GetProperty("waiting").GetProperty("days").EnumerateArray().Select(day => day.GetString())
            .Should().Equal("Monday", "Friday");
        own.GetProperty("instructorChanges").GetArrayLength().Should().Be(0);
        seenByStaff.GetProperty("instructorChanges").EnumerateArray().Should().ContainSingle()
            .Which.GetProperty("reason").GetString().Should().Be("Живу рядом");
        myStudents.EnumerateArray().Select(item => item.GetProperty("contractId").GetGuid()).Should().Equal(contractId);

        using var left = await student.DeleteAsync($"{practice}/waiting-list", CancellationToken);
        left.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await student.GetJsonAsync(practice)).GetProperty("waiting").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Skills_StayClosedForTheStudent_UntilTheInstructorOpensThem()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var (instructor, instructorUser) = await api.SignInAsync(UserRole.DrivingInstructor);
        using var instructorClient = instructor;
        var (student, studentUser) = await api.SignInAsync(UserRole.Student);
        using var studentClient = student;
        var contractId = await DrawUpContractAsync(admin, studentUser.UserId);
        var practice = $"/api/v1/driving-practice/contracts/{contractId}";
        using var chosen = await admin.SendJsonAsync(
            HttpMethod.Put, $"{practice}/instructor", new { InstructorId = instructorUser.UserId });

        var closed = await student.GetJsonAsync($"{practice}/skills");
        using var opened = await instructor.SendJsonAsync(
            HttpMethod.Put, $"{practice}/open-skills", new { SkillIds = new[] { BuiltInListItems.CityDriving.Id } });
        var open = await student.GetJsonAsync($"{practice}/skills");
        var all = await instructor.GetJsonAsync($"{practice}/skills");

        chosen.StatusCode.Should().Be(HttpStatusCode.NoContent);
        opened.StatusCode.Should().Be(HttpStatusCode.NoContent);
        closed.EnumerateArray().Should().NotContain(skill => skill.GetProperty("isOpen").GetBoolean());
        open.EnumerateArray().Where(skill => skill.GetProperty("isOpen").GetBoolean())
            .Select(skill => skill.GetProperty("skillId").GetGuid()).Should().Equal(BuiltInListItems.CityDriving.Id);
        all.GetArrayLength().Should().BeGreaterThanOrEqualTo(6);
    }

    [Fact]
    public async Task Instructor_SavesATypicalWeek_WhichOpensItsWindows()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var (instructor, instructorUser) = await api.SignInAsync(UserRole.DrivingInstructor);
        using var instructorClient = instructor;
        var vehicleId = await CreateVehicleAsync(admin);
        var week = new
        {
            LessonMinutes = 90,
            VehicleId = vehicleId,
            PlaceText = "У школы",
            OpensAutomatically = true,
            Windows = new[] { new { Day = "Tuesday", Start = "09:00:00" }, new { Day = "Thursday", Start = "15:30:00" } }
        };

        using var previewed = await instructor.SendJsonAsync(
            HttpMethod.Post, "/api/v1/driving-practice/typical-week/preview", new { Week = week });
        using var saved = await instructor.SendJsonAsync(
            HttpMethod.Put, "/api/v1/driving-practice/typical-week", new { Week = week, OpenNow = true });
        var read = await instructor.GetJsonAsync("/api/v1/driving-practice/typical-week");
        var period = string.Create(
            CultureInfo.InvariantCulture, $"fromUtc={DateTime.UtcNow.Date:O}&toUtc={DateTime.UtcNow.Date.AddDays(20):O}");
        var schedule = await instructor.GetJsonAsync($"/api/v1/driving-slots?{period}");
        var columns = await admin.GetJsonAsync("/api/v1/driving-practice/schedule-columns");

        previewed.StatusCode.Should().Be(HttpStatusCode.OK);
        saved.StatusCode.Should().Be(HttpStatusCode.OK);
        var toOpen = (await previewed.ReadJsonAsync()).GetProperty("toOpen").GetInt32();
        toOpen.Should().BePositive();
        schedule.GetArrayLength().Should().Be(toOpen);
        read.GetProperty("week").GetProperty("windows").GetArrayLength().Should().Be(2);
        columns.GetProperty("instructors").EnumerateArray().Select(item => item.GetProperty("id").GetGuid())
            .Should().Contain(instructorUser.UserId);
        columns.GetProperty("vehicles").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).Should().Contain(vehicleId);
    }

    [Fact]
    public async Task Administrator_ReadsAndChangesTheRules_WhichAManagerCannotChange()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        using var manager = await api.SignedInClientAsync(UserRole.Manager);
        var rules = await admin.GetJsonAsync("/api/v1/settings/practice-rules");

        using var saved = await admin.PutAsJsonAsync("/api/v1/settings/practice-rules", rules, CancellationToken);
        using var refused = await manager.PutAsJsonAsync("/api/v1/settings/practice-rules", rules, CancellationToken);

        rules.GetProperty("maxActiveBookings").GetInt32().Should().Be(2);
        rules.GetProperty("missedLesson").GetString().Should().Be(nameof(MissedLessonConsequence.BurnHours));
        saved.StatusCode.Should().Be(HttpStatusCode.NoContent);
        refused.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
