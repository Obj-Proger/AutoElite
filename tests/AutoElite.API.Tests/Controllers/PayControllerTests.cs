using System.Net;
using AutoElite.Domain.Enums;

namespace AutoElite.API.Tests.Controllers;

/// <summary>The rates, the adjustments and the pay of a month.</summary>
[Collection(nameof(ApiCollection))]
public sealed class PayControllerTests(ApiFactory api)
{
    private const string Pay = "/api/v1/pay";

    [Fact]
    public async Task Administrator_SetsARateAndAnAdjustment_AndTheInstructorSeesThePay()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var (instructor, user) = await api.SignInAsync(UserRole.DrivingInstructor);
        using var instructorClient = instructor;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var month = new DateOnly(today.Year, today.Month, 1);
        var terms = new { DrivingHour = 700m, BurntPercent = 50, MonthlySalary = 10_000m };

        using var set = await admin.SendJsonAsync(
            HttpMethod.Put, $"{Pay}/rates", new { user.UserId, StartsOn = month, Terms = terms });
        await admin.CreateAsync($"{Pay}/adjustments", new { user.UserId, Month = month, Amount = 1_050m, Reason = "Замена в субботу" });
        using var refused = await instructor.SendJsonAsync(
            HttpMethod.Put, $"{Pay}/rates", new { user.UserId, StartsOn = month, Terms = terms });
        var mine = await instructor.GetJsonAsync($"{Pay}/me?month={month:O}");
        var work = await instructor.GetJsonAsync($"{Pay}/work?month={month:O}");
        var everyone = await admin.GetJsonAsync($"{Pay}?month={month:O}");
        using var early = await admin.SendJsonAsync(HttpMethod.Post, $"{Pay}/close", new { Month = month, WithUnmarked = true });
        using var file = await admin.GetAsync($"{Pay}/export?month={month:O}&format=Excel", TestContext.Current.CancellationToken);

        set.StatusCode.Should().Be(HttpStatusCode.NoContent);
        refused.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        mine.GetProperty("sheet").GetProperty("total").GetDecimal().Should().Be(11_050);
        work.GetProperty("adjustments")[0].GetProperty("reason").GetString().Should().Be("Замена в субботу");
        everyone.GetProperty("staff").EnumerateArray()
            .Should().Contain(item => item.GetProperty("userId").GetGuid() == user.UserId);
        early.StatusCode.Should().Be(HttpStatusCode.Conflict);
        file.Content.Headers.ContentDisposition!.FileName.Should().Contain("pay-");
    }
}
