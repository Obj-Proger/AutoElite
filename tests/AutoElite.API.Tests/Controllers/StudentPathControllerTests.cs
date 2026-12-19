using System.Net;
using System.Text.Json;
using AutoElite.Domain.Enums;

namespace AutoElite.API.Tests.Controllers;

/// <summary>
/// The student's way through the API: the admission by hand, the report of the state exam and its confirmation, the
/// medical certificate, the certificate of training, the counts by stage and the section «Admission and exams».
/// </summary>
[Collection(nameof(ApiCollection))]
public sealed class StudentPathControllerTests(ApiFactory api)
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static async Task<(Guid CourseId, Guid ContractId)> DrawUpAsync(HttpClient admin, Guid studentId)
    {
        var courseId = await admin.CreateAsync("/api/v1/courses", new
        {
            Name = $"Категория B {Guid.NewGuid():N}",
            Category = LicenseCategory.B,
            PriceAmount = 45000m,
            TheoryHours = 134,
            PracticeHours = 56
        });
        var contractId = await admin.CreateAsync("/api/v1/contracts", new
        {
            StudentId = studentId,
            CourseId = courseId,
            Transmission = Transmission.Manual,
            StartDate = Today.AddMonths(-2),
            EndDate = Today.AddMonths(4)
        });

        return (courseId, contractId);
    }

    private static string Stage(JsonElement path) => path.GetProperty("stage").GetString()!;

    [Fact]
    public async Task Manager_AdmitsByHand_AndConfirmsTheStudentsReportOfTheStateExam()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var (student, studentUser) = await api.SignInAsync(UserRole.Student);
        using var studentClient = student;
        var (courseId, contractId) = await DrawUpAsync(admin, studentUser.UserId);
        var path = $"/api/v1/contracts/{contractId}/path";

        var learning = await student.GetJsonAsync(path);
        using var byStudent = await student.SendJsonAsync(
            HttpMethod.Post, $"/api/v1/contracts/{contractId}/admission", new { Reason = "Сам себе" });
        using var withoutReason = await admin.SendJsonAsync(
            HttpMethod.Post, $"/api/v1/contracts/{contractId}/admission", new { Reason = " " });
        using var admitted = await admin.SendJsonAsync(
            HttpMethod.Post, $"/api/v1/contracts/{contractId}/admission", new { Reason = "Сдал теорию в другой школе" });
        var afterAdmission = await admin.GetJsonAsync(path);
        var counts = await admin.GetJsonAsync($"/api/v1/contracts/stage-counts?courseId={courseId}");
        var admittedList = await admin.GetJsonAsync($"/api/v1/contracts?courseId={courseId}&stage=Admitted");
        using var revoked = await admin.SendJsonAsync(HttpMethod.Delete, $"/api/v1/contracts/{contractId}/admission");
        var afterRevoke = await admin.GetJsonAsync(path);

        learning.GetProperty("admission").GetProperty("isAdmitted").GetBoolean().Should().BeFalse();
        learning.GetProperty("admission").GetProperty("checks").EnumerateArray().Should().NotBeEmpty();
        Stage(learning).Should().Be(nameof(StudentStage.Learning));
        byStudent.StatusCode.Should().BeOneOf(HttpStatusCode.Forbidden, HttpStatusCode.NotFound);
        withoutReason.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        admitted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Stage(afterAdmission).Should().Be(nameof(StudentStage.Admitted));
        afterAdmission.GetProperty("admission").GetProperty("manual").GetProperty("reason").GetString()
            .Should().Be("Сдал теорию в другой школе");
        counts.GetProperty("total").GetInt32().Should().Be(1);
        counts.GetProperty("byStage").GetProperty(nameof(StudentStage.Admitted)).GetInt32().Should().Be(1);
        admittedList.GetProperty("items").EnumerateArray().Should().ContainSingle()
            .Which.GetProperty("stage").GetString().Should().Be(nameof(StudentStage.Admitted));
        revoked.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Stage(afterRevoke).Should().Be(nameof(StudentStage.Learning));
        afterRevoke.GetProperty("admission").GetProperty("manual").ValueKind.Should().Be(JsonValueKind.Null);

        using var reported = await student.SendJsonAsync(
            HttpMethod.Post, $"/api/v1/contracts/{contractId}/state-exam-attempts",
            new
            {
                Part = ExamKind.Theory,
                Outcome = StateExamOutcome.Passed,
                TakenOn = Today.AddDays(-1),
                Score = 1,
                Office = "МРЭО №3"
            });
        var attemptId = (await reported.ReadJsonAsync()).GetGuid();
        var pending = await admin.GetJsonAsync(path);
        using var confirmedByStudent = await student.SendJsonAsync(
            HttpMethod.Post, $"/api/v1/state-exam-attempts/{attemptId}/confirm");
        using var confirmed = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/state-exam-attempts/{attemptId}/confirm");
        using var changedByStudent = await student.SendJsonAsync(
            HttpMethod.Put, $"/api/v1/state-exam-attempts/{attemptId}",
            new { Part = ExamKind.Theory, Outcome = StateExamOutcome.Failed, TakenOn = Today.AddDays(-1) });
        var afterConfirmation = await student.GetJsonAsync(path);
        using var deleted = await admin.SendJsonAsync(HttpMethod.Delete, $"/api/v1/state-exam-attempts/{attemptId}");

        reported.StatusCode.Should().Be(HttpStatusCode.OK);
        var pendingAttempt = pending.GetProperty("stateExam").GetProperty("attempts").EnumerateArray().Should().ContainSingle().Which;
        pendingAttempt.GetProperty("reportedByStudent").GetBoolean().Should().BeTrue();
        pendingAttempt.GetProperty("isConfirmed").GetBoolean().Should().BeFalse();
        confirmedByStudent.StatusCode.Should().BeOneOf(HttpStatusCode.Forbidden, HttpStatusCode.NotFound);
        confirmed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        changedByStudent.StatusCode.Should().Be(HttpStatusCode.Conflict);
        afterConfirmation.GetProperty("stateExam").GetProperty("attempts")[0].GetProperty("isConfirmed").GetBoolean()
            .Should().BeTrue();
        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ReportSentAgainUnderTheSameIdentifier_IsRecordedOnce()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var (student, studentUser) = await api.SignInAsync(UserRole.Student);
        using var studentClient = student;
        var (_, contractId) = await DrawUpAsync(admin, studentUser.UserId);
        var (other, otherUser) = await api.SignInAsync(UserRole.Student);
        using var otherClient = other;
        var (_, otherContractId) = await DrawUpAsync(admin, otherUser.UserId);
        var attemptId = Guid.CreateVersion7();
        var report = new
        {
            AttemptId = attemptId,
            Part = ExamKind.Theory,
            Outcome = StateExamOutcome.Planned,
            TakenOn = Today.AddDays(9),
            TakenAt = "09:30:00"
        };

        using var first = await student.SendJsonAsync(HttpMethod.Post, $"/api/v1/contracts/{contractId}/state-exam-attempts", report);
        using var again = await student.SendJsonAsync(HttpMethod.Post, $"/api/v1/contracts/{contractId}/state-exam-attempts", report);
        using var elsewhere = await admin.SendJsonAsync(
            HttpMethod.Post, $"/api/v1/contracts/{otherContractId}/state-exam-attempts", report);
        var path = await admin.GetJsonAsync($"/api/v1/contracts/{contractId}/path");

        (await first.ReadJsonAsync()).GetGuid().Should().Be(attemptId);
        (await again.ReadJsonAsync()).GetGuid().Should().Be(attemptId);
        elsewhere.StatusCode.Should().Be(HttpStatusCode.Conflict);
        path.GetProperty("stateExam").GetProperty("attempts").EnumerateArray().Should().ContainSingle()
            .Which.GetProperty("id").GetGuid().Should().Be(attemptId);
    }

    [Fact]
    public async Task Manager_RecordsTheMedicalCertificate_AndTheCertificateWaitsForTheInternalExam()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var (student, studentUser) = await api.SignInAsync(UserRole.Student);
        using var studentClient = student;
        var (_, contractId) = await DrawUpAsync(admin, studentUser.UserId);
        var medical = $"/api/v1/students/{studentUser.UserId}/medical-certificate";
        var path = $"/api/v1/contracts/{contractId}/path";

        using var recorded = await admin.SendJsonAsync(HttpMethod.Put, medical, new
        {
            Number = "77 АБ 123456",
            Categories = "B",
            IssuedOn = Today.AddDays(-30),
            ValidUntil = Today.AddDays(20)
        });
        var withCertificate = await student.GetJsonAsync(path);
        var ending = await admin.GetJsonAsync($"/api/v1/contracts?studentId={studentUser.UserId}&medicalCertificateEnding=true");
        using var byStudent = await student.SendJsonAsync(HttpMethod.Delete, medical);
        using var removed = await admin.SendJsonAsync(HttpMethod.Delete, medical);
        var withoutCertificate = await admin.GetJsonAsync(path);
        using var certificate = await admin.SendJsonAsync(
            HttpMethod.Post, $"/api/v1/contracts/{contractId}/certificate",
            new { Number = withCertificate.GetProperty("rules").GetProperty("suggestedCertificateNumber").GetString(), IssuedOn = Today });

        recorded.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var details = withCertificate.GetProperty("medicalCertificate");
        details.GetProperty("number").GetString().Should().Be("77 АБ 123456");
        details.GetProperty("daysLeft").GetInt32().Should().BeInRange(19, 21);
        ending.GetProperty("items").EnumerateArray().Should().ContainSingle()
            .Which.GetProperty("medicalCertificateValidUntil").GetString().Should().NotBeNull();
        byStudent.StatusCode.Should().BeOneOf(HttpStatusCode.Forbidden, HttpStatusCode.NotFound);
        removed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        withoutCertificate.GetProperty("medicalCertificate").ValueKind.Should().Be(JsonValueKind.Null);
        certificate.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await certificate.ReadJsonAsync()).GetProperty("code").GetString().Should().Be("Contract.InternalExamNotPassed");
    }

    [Fact]
    public async Task Administrator_ReadsAndSavesTheSectionAdmissionAndExams_WhichOthersOnlyRead()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        using var manager = await api.SignedInClientAsync(UserRole.Manager);

        var section = await manager.GetJsonAsync("/api/v1/settings/exams");
        using var byManager = await manager.SendJsonAsync(HttpMethod.Put, "/api/v1/settings/exams", section);
        using var saved = await admin.SendJsonAsync(HttpMethod.Put, "/api/v1/settings/exams", section);
        using var outOfRange = await admin.SendJsonAsync(HttpMethod.Put, "/api/v1/settings/exams", new
        {
            Admission = section.GetProperty("admission"),
            NotAdmittedPolicy = section.GetProperty("notAdmittedPolicy").GetString(),
            FreeExamRetakes = 99,
            MedicalCertificateReminderDays = 30,
            ContractCompletion = section.GetProperty("contractCompletion").GetString(),
            StudentsMayReportStateExam = true,
            StateExam = section.GetProperty("stateExam")
        });

        section.GetProperty("admission").GetProperty("theoryPercent").GetInt32().Should().BeInRange(1, 100);
        section.GetProperty("stateExam").GetProperty("retakeDays").GetInt32().Should().BePositive();
        byManager.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        saved.StatusCode.Should().Be(HttpStatusCode.NoContent);
        outOfRange.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
