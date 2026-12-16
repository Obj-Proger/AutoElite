using System.Net;
using System.Net.Http.Json;
using AutoElite.Domain.Enums;

namespace AutoElite.API.Tests.Controllers;

/// <summary>What the public website reads without signing in, and what administrators change of it.</summary>
[Collection(nameof(ApiCollection))]
public sealed class PublicControllerTests(ApiFactory api)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static async Task<string?> CodeOfAsync(HttpResponseMessage response) =>
        (await response.ReadJsonAsync()).GetProperty("code").GetString();

    private static async Task<Guid> CreateCourseAsync(HttpClient admin, string name) =>
        await admin.CreateAsync("/api/v1/courses", new
        {
            Name = name,
            Category = LicenseCategory.B,
            PriceAmount = 45000m,
            TheoryHours = 134,
            PracticeHours = 56,
            Description = "Полный курс"
        });

    [Fact]
    public async Task Visitor_ReadsTheSchoolWithItsProfileAndOnlyTheCoursesShownOnSite()
    {
        using var anonymous = api.CreateClient();
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var shownName = $"На сайте {Guid.NewGuid():N}";
        var hiddenName = $"Скрыт {Guid.NewGuid():N}";
        var shownId = await CreateCourseAsync(admin, shownName);
        var hiddenId = await CreateCourseAsync(admin, hiddenName);

        using var hidden = await admin.PutAsJsonAsync(
            $"/api/v1/courses/{hiddenId}/shown-on-site", new { IsShown = false }, CancellationToken);
        using var profile = await admin.PutAsJsonAsync("/api/v1/settings/profile", new
        {
            Name = "Автошкола тестов",
            Description = "Учим водить",
            Phone = "+74950000100",
            Email = "info@example.com",
            TimeZoneId = "Europe/Moscow"
        }, CancellationToken);
        var version = await api.PrivacyPolicyVersionAsync();
        var school = await anonymous.GetJsonAsync("/api/v1/public/school");
        var hiddenCourse = await admin.GetJsonAsync($"/api/v1/courses/{hiddenId}");

        hidden.StatusCode.Should().Be(HttpStatusCode.NoContent);
        profile.StatusCode.Should().Be(HttpStatusCode.NoContent);
        hiddenCourse.GetProperty("isShownOnSite").GetBoolean().Should().BeFalse();
        school.GetProperty("name").GetString().Should().Be("Автошкола тестов");
        school.GetProperty("description").GetString().Should().Be("Учим водить");
        school.GetProperty("phone").GetString().Should().Be("+74950000100");
        school.GetProperty("email").GetString().Should().Be("info@example.com");
        school.GetProperty("privacyPolicyVersion").GetInt32().Should().Be(version);
        var courses = school.GetProperty("courses").EnumerateArray().ToList();
        courses.Should().ContainSingle(course => course.GetProperty("id").GetGuid() == shownId)
            .Which.GetProperty("description").GetString().Should().Be("Полный курс");
        courses.Should().NotContain(course => course.GetProperty("id").GetGuid() == hiddenId);
    }

    [Fact]
    public async Task Administrator_PublishesAPolicy_WhichVisitorsReadAndAgreeTo()
    {
        using var anonymous = api.CreateClient();
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var earlier = await api.PrivacyPolicyVersionAsync();
        var text = $"Политика {Guid.NewGuid():N}";

        using var published = await admin.PostAsJsonAsync("/api/v1/settings/privacy-policy", new { Text = text }, CancellationToken);
        var version = await published.Content.ReadFromJsonAsync<int>(CancellationToken);
        var policy = await anonymous.GetJsonAsync("/api/v1/public/privacy-policy");
        using var outdated = await anonymous.SendJsonAsync(HttpMethod.Post, "/api/v1/leads/requests", new
        {
            ContactName = "Анна Петрова",
            Phone = "+79990001123",
            ConsentedPolicyVersion = earlier
        });
        using var withoutConsent = await anonymous.SendJsonAsync(HttpMethod.Post, "/api/v1/leads/requests", new
        {
            ContactName = "Анна Петрова",
            Phone = "+79990001123"
        });
        using var accepted = await anonymous.SendJsonAsync(HttpMethod.Post, "/api/v1/leads/requests", new
        {
            ContactName = "Анна Петрова",
            Phone = "+79990001123",
            ConsentedPolicyVersion = version
        });

        published.StatusCode.Should().Be(HttpStatusCode.OK);
        version.Should().Be(earlier + 1);
        policy.GetProperty("version").GetInt32().Should().Be(version);
        policy.GetProperty("text").GetString().Should().Be(text);
        outdated.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await CodeOfAsync(outdated)).Should().Be("PrivacyPolicy.ConsentOutdated");
        withoutConsent.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CodeOfAsync(withoutConsent)).Should().Be("PrivacyPolicy.ConsentRequired");
        accepted.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Manager_CannotChangeWhatTheWebsiteSays()
    {
        using var manager = await api.SignedInClientAsync(UserRole.Manager);

        using var profile = await manager.PutAsJsonAsync("/api/v1/settings/profile", new { Name = "Другая школа" }, CancellationToken);
        using var policy = await manager.PostAsJsonAsync("/api/v1/settings/privacy-policy", new { Text = "Текст" }, CancellationToken);

        profile.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        policy.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
