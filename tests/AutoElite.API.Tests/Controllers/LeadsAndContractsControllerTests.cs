using System.Net;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.API.Tests.Controllers;

/// <summary>A lead from the public form to the contract of its student.</summary>
[Collection(nameof(ApiCollection))]
public sealed class LeadsAndContractsControllerTests(ApiFactory api)
{
    // A start in the past, so that a contract can be closed today.
    private static readonly DateOnly _start = new(2026, 10, 1);

    private static async Task<Guid> CreateCourseAsync(HttpClient admin) =>
        await admin.CreateAsync("/api/v1/courses", new
        {
            Name = $"Категория B {Guid.NewGuid():N}",
            Category = LicenseCategory.B,
            PriceAmount = 45000m,
            TheoryHours = 134,
            PracticeHours = 56
        });

    [Fact]
    public async Task PublicRequest_IsAcceptedWithoutSigningIn()
    {
        using var anonymous = api.CreateClient();

        using var response = await anonymous.SendJsonAsync(
            HttpMethod.Post,
            "/api/v1/leads/requests",
            new
            {
                ContactName = "Анна Петрова",
                Phone = "+79990001122",
                DesiredCategory = LicenseCategory.B,
                ConsentedPolicyVersion = await api.PrivacyPolicyVersionAsync()
            });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task PublicRequestFromAnAdvertisement_IsFoundAsAMatchAndPlannedForToday()
    {
        using var anonymous = api.CreateClient();
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var phone = $"+7999{Random.Shared.Next(1000000, 9999999)}";

        using var submitted = await anonymous.SendJsonAsync(
            HttpMethod.Post,
            "/api/v1/leads/requests",
            new
            {
                ContactName = "Мария Белова",
                Phone = phone,
                ConsentedPolicyVersion = await api.PrivacyPolicyVersionAsync(),
                UtmSource = "yandex",
                UtmMedium = "cpc",
                UtmCampaign = "winter",
                LandingPage = "/"
            });
        var secondId = await admin.CreateAsync(
            "/api/v1/leads", new { ContactName = "Мария Белова", Phone = phone, SourceId = BuiltInListItems.PhoneCall.Id });
        var matches = await admin.GetJsonAsync(
            $"/api/v1/leads/matches?phone={Uri.EscapeDataString(phone)}&exceptLeadId={secondId}");
        var firstId = matches.GetProperty("leads").EnumerateArray().Single().GetProperty("id").GetGuid();
        var contactAt = DateTime.UtcNow.AddHours(1);
        using var planned = await admin.SendJsonAsync(
            HttpMethod.Put, $"/api/v1/leads/{firstId}/next-contact", new { ContactAtUtc = contactAt, Note = "Рассказать о группах" });
        var today = await admin.GetJsonAsync(
            $"/api/v1/leads?search={Uri.EscapeDataString(phone)}&nextContactBeforeUtc={DateTime.UtcNow.AddDays(1):O}");
        var first = await admin.GetJsonAsync($"/api/v1/leads/{firstId}");
        using var contacted = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/leads/{firstId}/contacted");
        using var again = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/leads/{firstId}/contacted");

        submitted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        matches.GetProperty("leads").EnumerateArray().Single().GetProperty("byPhone").GetBoolean().Should().BeTrue();
        planned.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var row = today.GetProperty("items").EnumerateArray().Should().ContainSingle().Which;
        row.GetProperty("id").GetGuid().Should().Be(firstId);
        row.GetProperty("hasMatches").GetBoolean().Should().BeTrue();
        row.GetProperty("nextContactNote").GetString().Should().Be("Рассказать о группах");
        first.GetProperty("attribution").GetProperty("source").GetString().Should().Be("yandex");
        first.GetProperty("attribution").GetProperty("campaign").GetString().Should().Be("winter");
        first.GetProperty("activities").EnumerateArray().Select(activity => activity.GetProperty("kind").GetString())
            .Should().Contain(nameof(LeadActivityKind.NextContactSet));
        contacted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        again.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Manager_WorksALeadAndConvertsItIntoTheContractOfANewStudent()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var courseId = await CreateCourseAsync(admin);
        var leadId = await admin.CreateAsync(
            "/api/v1/leads", new { ContactName = "Иван Сидоров", Phone = "+79990002233", SourceId = BuiltInListItems.PhoneCall.Id });
        var studentEmail = $"{Guid.NewGuid():N}@example.com";

        using var started = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/leads/{leadId}/start-work");
        var noteId = await admin.CreateAsync($"/api/v1/leads/{leadId}/notes", new { Text = "Перезвонить вечером" });
        using var converted = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/leads/{leadId}/conversion", new
        {
            LastName = "Сидоров",
            FirstName = "Иван",
            Email = studentEmail,
            PreferredLanguage = Language.Russian,
            CourseId = courseId,
            Transmission = Transmission.Manual,
            StartDate = _start,
            EndDate = _start.AddMonths(3),
            Offer = new { StudentBirthDate = new DateOnly(2000, 1, 1) }
        });
        var conversion = await converted.ReadJsonAsync();
        var contractId = conversion.GetProperty("contractId").GetGuid();
        var lead = await admin.GetJsonAsync($"/api/v1/leads/{leadId}");

        started.StatusCode.Should().Be(HttpStatusCode.NoContent);
        converted.StatusCode.Should().Be(HttpStatusCode.Created);
        converted.Headers.Location!.AbsolutePath.Should().Be($"/api/v1/contracts/{contractId}");
        lead.GetProperty("status").GetString().Should().Be(nameof(LeadStatus.Converted));
        lead.GetProperty("contractId").GetGuid().Should().Be(contractId);
        lead.GetProperty("notes").EnumerateArray().Select(note => note.GetProperty("id").GetGuid()).Should().Equal(noteId);

        using var student = await api.SignInRegisteredAsync(conversion.GetProperty("studentId").GetGuid(), studentEmail);
        var own = await student.GetJsonAsync("/api/v1/me/contracts");
        var contract = await student.GetJsonAsync($"/api/v1/contracts/{contractId}");

        own.EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).Should().Equal(contractId);
        contract.GetProperty("courseId").GetGuid().Should().Be(courseId);
        contract.GetProperty("priceAmount").GetDecimal().Should().Be(45000m);
        contract.GetProperty("status").GetString().Should().Be(nameof(ContractStatus.Active));
    }

    [Fact]
    public async Task ConvertedStudent_WritesToTheCuratorWhoHandsTheStudentOverWhenLeaving()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var (managerSession, manager) = await api.SignInAsync(UserRole.Manager);
        using var managerClient = managerSession;
        var (successorSession, successor) = await api.SignInAsync(UserRole.Manager);
        using var successorClient = successorSession;
        var courseId = await CreateCourseAsync(admin);
        var leadId = await admin.CreateAsync("/api/v1/leads", new
        {
            ContactName = "Олег Лебедев",
            Phone = $"+7999{Random.Shared.Next(1000000, 9999999)}",
            SourceId = BuiltInListItems.PhoneCall.Id,
            ManagerId = manager.UserId
        });
        var studentEmail = $"{Guid.NewGuid():N}@example.com";
        using var converted = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/leads/{leadId}/conversion", new
        {
            LastName = "Лебедев",
            FirstName = "Олег",
            Email = studentEmail,
            PreferredLanguage = Language.Russian,
            CourseId = courseId,
            Transmission = Transmission.Manual,
            StartDate = _start,
            EndDate = _start.AddMonths(3),
            Offer = new { StudentBirthDate = new DateOnly(2000, 1, 1) }
        });
        var conversion = await converted.ReadJsonAsync();
        var contractId = conversion.GetProperty("contractId").GetGuid();
        using var student = await api.SignInRegisteredAsync(conversion.GetProperty("studentId").GetGuid(), studentEmail);

        var myCurator = await student.GetJsonAsync("/api/v1/me/curator");
        using var opened = await student.SendJsonAsync(HttpMethod.Post, "/api/v1/chats/office", new { });
        var chatId = (await opened.ReadJsonAsync()).GetProperty("chatId").GetGuid();
        var mine = await managerClient.GetJsonAsync($"/api/v1/contracts?curatorId={manager.UserId}");
        using var refused = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/users/{manager.UserId}/deactivate");
        var handover = await admin.GetJsonAsync($"/api/v1/users/{manager.UserId}/handover");
        using var deactivated = await admin.SendJsonAsync(
            HttpMethod.Post, $"/api/v1/users/{manager.UserId}/deactivate", new { StudentsCuratorId = successor.UserId });
        var contract = await admin.GetJsonAsync($"/api/v1/contracts/{contractId}");
        using var reopened = await successorClient.SendJsonAsync(
            HttpMethod.Post, "/api/v1/chats/office", new { StudentId = conversion.GetProperty("studentId").GetGuid() });

        converted.StatusCode.Should().Be(HttpStatusCode.Created);
        myCurator.GetProperty("curator").GetProperty("id").GetGuid().Should().Be(manager.UserId);
        opened.StatusCode.Should().Be(HttpStatusCode.OK);
        mine.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).Should().Contain(contractId);
        refused.StatusCode.Should().Be(HttpStatusCode.Conflict);
        handover.GetProperty("students").GetInt32().Should().Be(1);
        deactivated.StatusCode.Should().Be(HttpStatusCode.NoContent);
        contract.GetProperty("curator").GetProperty("id").GetGuid().Should().Be(successor.UserId);
        reopened.StatusCode.Should().Be(HttpStatusCode.OK);
        (await reopened.ReadJsonAsync()).GetProperty("chatId").GetGuid().Should().Be(chatId);
    }

    [Fact]
    public async Task LostLead_IsReopened()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var leadId = await admin.CreateAsync(
            "/api/v1/leads", new { ContactName = "Ольга Ким", Email = "olga.kim@example.com", SourceId = BuiltInListItems.Website.Id });

        using var lost = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/leads/{leadId}/lost", new { ReasonId = BuiltInListItems.TooExpensive.Id, Comment = "Нашли дешевле" });
        var lostLead = await admin.GetJsonAsync($"/api/v1/leads/{leadId}");
        using var reopened = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/leads/{leadId}/reopen");
        var reopenedLead = await admin.GetJsonAsync($"/api/v1/leads/{leadId}");

        lost.StatusCode.Should().Be(HttpStatusCode.NoContent);
        lostLead.GetProperty("lostReasonId").GetGuid().Should().Be(BuiltInListItems.TooExpensive.Id);
        lostLead.GetProperty("lostReasonName").GetString().Should().NotBeNullOrWhiteSpace();
        lostLead.GetProperty("lostComment").GetString().Should().Be("Нашли дешевле");
        reopened.StatusCode.Should().Be(HttpStatusCode.NoContent);
        reopenedLead.GetProperty("status").GetString().Should().NotBe(nameof(LeadStatus.Lost));
    }

    [Fact]
    public async Task Manager_TakesOnLeadsUpToTheLimitThatTheAdministratorSets()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var (manager, managerUser) = await api.SignInAsync(UserRole.Manager);
        using var managerClient = manager;
        var first = await admin.CreateAsync(
            "/api/v1/leads", new { ContactName = "Пётр Первый", Phone = "+79990003344", SourceId = BuiltInListItems.PhoneCall.Id });
        var second = await admin.CreateAsync(
            "/api/v1/leads", new { ContactName = "Павел Второй", Phone = "+79990003355", SourceId = BuiltInListItems.PhoneCall.Id });

        using var limited = await admin.SendJsonAsync(
            HttpMethod.Put, $"/api/v1/users/{managerUser.UserId}/lead-limit", new { LeadLimit = 1 });
        using var taken = await manager.SendJsonAsync(HttpMethod.Post, $"/api/v1/leads/{first}/start-work");
        using var refused = await manager.SendJsonAsync(HttpMethod.Post, $"/api/v1/leads/{second}/start-work");
        using var given = await admin.SendJsonAsync(
            HttpMethod.Put, $"/api/v1/leads/{second}/manager", new { ManagerId = managerUser.UserId });
        using var startedByAdministrator = await admin.SendJsonAsync(HttpMethod.Post, $"/api/v1/leads/{second}/start-work");
        var workload = await manager.GetJsonAsync("/api/v1/me/lead-workload");
        var card = await admin.GetJsonAsync($"/api/v1/users/{managerUser.UserId}");
        var firstLead = await admin.GetJsonAsync($"/api/v1/leads/{first}");

        limited.StatusCode.Should().Be(HttpStatusCode.NoContent);
        taken.StatusCode.Should().Be(HttpStatusCode.NoContent);
        firstLead.GetProperty("managerId").GetGuid().Should().Be(managerUser.UserId);
        refused.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await refused.ReadJsonAsync()).GetProperty("code").GetString().Should().Be("Lead.ManagerAtLimit");
        given.StatusCode.Should().Be(HttpStatusCode.NoContent);
        startedByAdministrator.StatusCode.Should().Be(HttpStatusCode.NoContent);
        workload.GetProperty("inProgress").GetInt32().Should().Be(2);
        workload.GetProperty("limit").GetInt32().Should().Be(1);
        card.GetProperty("leadLimit").GetInt32().Should().Be(1);
        card.GetProperty("leadsInProgress").GetInt32().Should().Be(2);
    }

    [Fact]
    public async Task Manager_CannotChangeALeadLimit()
    {
        var (manager, managerUser) = await api.SignInAsync(UserRole.Manager);
        using var managerClient = manager;

        using var response = await manager.SendJsonAsync(
            HttpMethod.Put, $"/api/v1/users/{managerUser.UserId}/lead-limit", new { LeadLimit = 100 });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Manager_ChangesTheTermsOfAContractAndTerminatesIt()
    {
        using var admin = await api.SignedInClientAsync(UserRole.Administrator);
        var student = await api.InviteAsync(UserRole.Student);
        var courseId = await CreateCourseAsync(admin);
        var contractId = await admin.CreateAsync("/api/v1/contracts", new
        {
            StudentId = student.UserId,
            CourseId = courseId,
            Transmission = Transmission.Manual,
            StartDate = _start,
            EndDate = _start.AddMonths(3)
        });
        var contracts = $"/api/v1/contracts/{contractId}";

        using var priced = await admin.SendJsonAsync(HttpMethod.Put, $"{contracts}/price", new { PriceAmount = 40000m });
        using var automatic = await admin.SendJsonAsync(
            HttpMethod.Put, $"{contracts}/transmission", new { Transmission = Transmission.Automatic });
        using var moved = await admin.SendJsonAsync(
            HttpMethod.Put, $"{contracts}/dates", new { StartDate = _start, EndDate = _start.AddMonths(4) });
        using var terminated = await admin.SendJsonAsync(
            HttpMethod.Post, $"{contracts}/terminate", new { Reason = "Переезд", TerminatedOn = DateOnly.FromDateTime(DateTime.UtcNow) });
        var contract = await admin.GetJsonAsync(contracts);
        var found = await admin.GetJsonAsync($"/api/v1/contracts?studentId={student.UserId}&status=Terminated");

        priced.StatusCode.Should().Be(HttpStatusCode.NoContent);
        automatic.StatusCode.Should().Be(HttpStatusCode.NoContent);
        moved.StatusCode.Should().Be(HttpStatusCode.NoContent);
        terminated.StatusCode.Should().Be(HttpStatusCode.NoContent);
        contract.GetProperty("priceAmount").GetDecimal().Should().Be(40000m);
        contract.GetProperty("transmission").GetString().Should().Be(nameof(Transmission.Automatic));
        contract.GetProperty("endDate").GetString().Should().Be("2027-02-01");
        contract.GetProperty("terminationReason").GetString().Should().Be("Переезд");
        found.GetProperty("totalCount").GetInt32().Should().Be(1);
    }
}
