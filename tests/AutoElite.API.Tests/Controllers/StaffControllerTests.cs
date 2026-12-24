using System.Net;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.API.Tests.Controllers;

/// <summary>The documents and the absences of the staff, and what an absence does to the lessons.</summary>
[Collection(nameof(ApiCollection))]
public sealed class StaffControllerTests(ApiFactory api)
{
    private const string Staff = "/api/v1/staff";

    [Fact]
    public async Task Vacation_AskedForAndApproved_ClosesTheWindowsUntilItIsCalledOff()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var (instructor, user) = await api.SignInAsync(UserRole.DrivingInstructor);
        using var instructorClient = instructor;
        var vehicleId = await admin.CreateAsync("/api/v1/vehicles", new
        {
            Plate = "S" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            Make = "Lada",
            Model = "Vesta",
            Year = 2023,
            Category = LicenseCategory.B,
            Transmission = Transmission.Manual
        });
        var start = DateTime.UtcNow.Date.AddDays(5).AddHours(9);
        var day = DateOnly.FromDateTime(start);
        await instructor.CreateAsync(
            "/api/v1/driving-slots", new { VehicleId = vehicleId, StartUtc = start, EndUtc = start.AddHours(2) });

        var preview = await instructor.GetJsonAsync($"{Staff}/absences/preview?from={day:O}&until={day:O}");
        using var asked = await instructor.SendJsonAsync(
            HttpMethod.Post, $"{Staff}/absences", new { Kind = AbsenceKind.Vacation, From = day, Until = day });
        var waiting = await admin.GetJsonAsync($"{Staff}/absences?onlyRequested=true&userId={user.UserId}");
        var absence = $"{Staff}/absences/{waiting[0].GetProperty("id").GetGuid()}";
        using var approved = await admin.SendJsonAsync(HttpMethod.Post, $"{absence}/decision", new { IsApproved = true });
        var outcome = await approved.ReadJsonAsync();
        using var offered = await instructor.SendJsonAsync(
            HttpMethod.Post, "/api/v1/driving-slots",
            new { VehicleId = vehicleId, StartUtc = start.AddHours(4), EndUtc = start.AddHours(5) });
        var card = await instructor.GetJsonAsync($"{Staff}/me");
        using var cancelled = await instructor.SendJsonAsync(HttpMethod.Delete, absence);

        preview.GetProperty("freeWindows").GetInt32().Should().Be(1);
        asked.StatusCode.Should().Be(HttpStatusCode.OK);
        waiting.GetArrayLength().Should().Be(1);
        outcome.GetProperty("windows").GetProperty("closedWindows").GetInt32().Should().Be(1);
        offered.IsSuccessStatusCode.Should().BeFalse();
        card.GetProperty("absences").GetArrayLength().Should().Be(1);
        (await cancelled.ReadJsonAsync()).GetProperty("windows").GetProperty("openedWindows").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task Papers_AreKeptByTheAdministratorAndSeenByTheirOwner()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var (instructor, user) = await api.SignInAsync(UserRole.DrivingInstructor);
        using var instructorClient = instructor;
        var paper = new { KindId = BuiltInListItems.DrivingLicence.Id, Number = "99 11", ValidUntil = new DateOnly(2040, 1, 1) };

        using var refused = await instructor.SendJsonAsync(HttpMethod.Post, $"{Staff}/{user.UserId}/papers", paper);
        using var added = await admin.SendJsonAsync(HttpMethod.Post, $"{Staff}/{user.UserId}/papers", paper);
        var card = await instructor.GetJsonAsync($"{Staff}/me");
        var staff = await admin.GetJsonAsync($"{Staff}?role=DrivingInstructor");

        refused.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        added.StatusCode.Should().Be(HttpStatusCode.Created);
        card.GetProperty("person").GetProperty("papers")[0].GetProperty("number").GetString().Should().Be("99 11");
        staff.EnumerateArray().Should().Contain(item => item.GetProperty("id").GetGuid() == user.UserId);
    }

    [Fact]
    public async Task Rules_AreReadAndSaved()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);

        var rules = await admin.GetJsonAsync("/api/v1/settings/staff");
        using var saved = await admin.SendJsonAsync(HttpMethod.Put, "/api/v1/settings/staff", rules);

        rules.GetProperty("vacationNeedsApproval").GetBoolean().Should().BeTrue();
        saved.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
