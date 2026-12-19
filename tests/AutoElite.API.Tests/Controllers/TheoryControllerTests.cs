using System.Net;
using System.Text.Json;
using AutoElite.Domain.Enums;

namespace AutoElite.API.Tests.Controllers;

/// <summary>
/// The theory by academic hours through the API: the plan of a course, the schedule of a group by a template, a lesson
/// cancelled with its topics shifted, the programme of a student, the section «Theory» and the days off.
/// </summary>
[Collection(nameof(ApiCollection))]
public sealed class TheoryControllerTests(ApiFactory api)
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static DateOnly NextMonday()
    {
        var day = Today.AddDays(2);
        while (day.DayOfWeek != DayOfWeek.Monday)
            day = day.AddDays(1);

        return day;
    }

    private static IEnumerable<Guid> TopicsOf(JsonElement lesson) =>
        lesson.GetProperty("parts").EnumerateArray().Select(part => part.GetProperty("topicId").GetGuid());

    [Fact]
    public async Task Instructor_SchedulesTheGroupByATemplate_AndTheStudentSeesTheProgramme()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var (instructor, instructorUser) = await api.SignInAsync(UserRole.TheoryInstructor);
        using var instructorClient = instructor;
        var (student, studentUser) = await api.SignInAsync(UserRole.Student);
        using var studentClient = student;
        var courseId = await admin.CreateAsync("/api/v1/courses", new
        {
            Name = $"Категория B {Guid.NewGuid():N}",
            Category = LicenseCategory.B,
            PriceAmount = 45000m,
            TheoryHours = 4,
            PracticeHours = 56
        });
        var signs = await admin.CreateAsync($"/api/v1/courses/{courseId}/topics", new { Title = "Дорожные знаки" });
        var markings = await admin.CreateAsync($"/api/v1/courses/{courseId}/topics", new { Title = "Разметка" });
        var groupId = await admin.CreateAsync("/api/v1/study-groups", new
        {
            Name = $"Группа {Guid.NewGuid():N}",
            CourseId = courseId,
            TheoryInstructorId = instructorUser.UserId,
            StartDate = Today,
            EndDate = Today.AddMonths(3),
            Capacity = 10
        });
        var contractId = await admin.CreateAsync("/api/v1/contracts", new
        {
            StudentId = studentUser.UserId,
            CourseId = courseId,
            Transmission = Transmission.Manual,
            StartDate = Today.AddMonths(-1),
            EndDate = Today.AddMonths(5)
        });
        await admin.CreateAsync($"/api/v1/study-groups/{groupId}/members", new { ContractId = contractId });
        var plan = new
        {
            Days = new[] { DayOfWeek.Monday, DayOfWeek.Thursday },
            StartTime = "18:00:00",
            AcademicHours = 2,
            Format = LessonFormat.InPerson,
            FirstDay = NextMonday()
        };

        using var notPlanned = await instructor.SendJsonAsync(HttpMethod.Post, $"/api/v1/study-groups/{groupId}/schedule/preview", plan);
        using var split = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/courses/{courseId}/split-theory-hours");
        using var planned = await admin.SendJsonAsync(
            HttpMethod.Put, $"/api/v1/courses/{courseId}/topics/{markings}/plan", new { AcademicHours = 2, TestTopicIds = new[] { signs } });
        using var preview = await instructor.SendJsonAsync(HttpMethod.Post, $"/api/v1/study-groups/{groupId}/schedule/preview", plan);
        var previewBody = await preview.ReadJsonAsync();
        using var applied = await instructor.SendJsonAsync(HttpMethod.Post, $"/api/v1/study-groups/{groupId}/schedule", plan);
        var theory = await instructor.GetJsonAsync($"/api/v1/study-groups/{groupId}/theory");
        var programme = await student.GetJsonAsync($"/api/v1/me/theory/{contractId}");
        var firstLesson = theory.GetProperty("lessons")[0].GetProperty("lessonId").GetGuid();
        var cancel = new { Kind = "Cancel", ShiftTopics = true, Reason = "Болезнь преподавателя" };
        var changePreview = await (await instructor.SendJsonAsync(
            HttpMethod.Post, $"/api/v1/theory-lessons/{firstLesson}/change/preview", cancel)).ReadJsonAsync();
        using var byStudent = await student.SendJsonAsync(HttpMethod.Post, $"/api/v1/theory-lessons/{firstLesson}/change", cancel);
        using var changed = await instructor.SendJsonAsync(HttpMethod.Post, $"/api/v1/theory-lessons/{firstLesson}/change", cancel);
        var lesson = await instructor.GetJsonAsync($"/api/v1/theory-lessons/{firstLesson}");
        var byStaff = await instructor.GetJsonAsync($"/api/v1/contracts/{contractId}/theory");

        notPlanned.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await notPlanned.ReadJsonAsync()).GetProperty("code").GetString().Should().Be("Theory.TopicsNotPlanned");
        split.StatusCode.Should().Be(HttpStatusCode.NoContent);
        planned.StatusCode.Should().Be(HttpStatusCode.NoContent);
        preview.StatusCode.Should().Be(HttpStatusCode.OK);
        previewBody.GetProperty("lessons").GetArrayLength().Should().Be(2);
        previewBody.GetProperty("lessonMinutes").GetInt32().Should().Be(100);
        applied.StatusCode.Should().Be(HttpStatusCode.OK);
        theory.GetProperty("lessons").GetArrayLength().Should().Be(2);
        theory.GetProperty("plannedHours").GetInt32().Should().Be(4);
        theory.GetProperty("template").GetProperty("days").EnumerateArray().Select(day => day.GetString())
            .Should().Equal(nameof(DayOfWeek.Monday), nameof(DayOfWeek.Thursday));
        programme.GetProperty("plannedHours").GetInt32().Should().Be(4);
        programme.GetProperty("topics").EnumerateArray().Select(topic => topic.GetProperty("state").GetString())
            .Should().Equal(nameof(TopicState.Ahead), nameof(TopicState.Ahead));
        changePreview.GetProperty("added").GetArrayLength().Should().Be(1);
        byStudent.StatusCode.Should().BeOneOf(HttpStatusCode.Forbidden, HttpStatusCode.NotFound);
        changed.StatusCode.Should().Be(HttpStatusCode.OK);
        lesson.GetProperty("status").GetString().Should().Be(nameof(TheoryLessonStatus.Cancelled));
        byStaff.GetProperty("lessons").EnumerateArray()
            .Where(item => item.GetProperty("status").GetString() == nameof(TheoryLessonStatus.Scheduled))
            .SelectMany(TopicsOf).Should().Equal(signs, markings);
    }

    [Fact]
    public async Task Administrator_ChangesTheSectionTheory_AndKeepsTheDaysOff()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        using var student = await api.SignedInClientAsync(UserRole.Student);
        var settings = await admin.GetJsonAsync("/api/v1/settings/theory");
        var changed = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(settings.GetRawText())!;
        changed["selfStudyPassPercent"] = JsonSerializer.SerializeToElement(90);
        changed["materialVisibility"] = JsonSerializer.SerializeToElement(nameof(MaterialVisibility.All));

        using var updated = await admin.SendJsonAsync(HttpMethod.Put, "/api/v1/settings/theory", changed);
        using var byStudent = await student.SendJsonAsync(HttpMethod.Put, "/api/v1/settings/theory", changed);
        var read = await student.GetJsonAsync("/api/v1/settings/theory");
        var dayId = await admin.CreateAsync("/api/v1/non-working-days", new
        {
            StartDate = new DateOnly(2032, 1, 1),
            EndDate = new DateOnly(2032, 1, 8),
            Name = "Новогодние каникулы"
        });
        var days = await admin.GetJsonAsync("/api/v1/non-working-days?from=2032-01-05&to=2032-01-31");
        using var deleted = await admin.SendJsonAsync(HttpMethod.Delete, $"/api/v1/non-working-days/{dayId}");
        using var restored = await admin.SendJsonAsync(HttpMethod.Put, "/api/v1/settings/theory", settings);

        updated.StatusCode.Should().Be(HttpStatusCode.NoContent);
        byStudent.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        read.GetProperty("selfStudyPassPercent").GetInt32().Should().Be(90);
        read.GetProperty("materialVisibility").GetString().Should().Be(nameof(MaterialVisibility.All));
        days.EnumerateArray().Should().ContainSingle().Which.GetProperty("id").GetGuid().Should().Be(dayId);
        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        restored.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
