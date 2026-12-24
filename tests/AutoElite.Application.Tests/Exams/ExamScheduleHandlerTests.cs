using AutoElite.Application.Exams;
using AutoElite.Application.Exams.CancelExam;
using AutoElite.Application.Exams.RescheduleExam;
using AutoElite.Application.Exams.ScheduleExam;
using AutoElite.Application.Settings;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;

namespace AutoElite.Application.Tests.Exams;

public class ExamScheduleHandlerTests
{
    private static readonly DateTime _time = ExamFixture.ExamTime;

    private readonly ExamFixture _fixture = new();

    private Task<Result<Guid>> Schedule(ExamKind kind, Guid? templateId, FakeCurrentUser? caller = null, DateTime? time = null, Guid? examinerId = null, int? minutes = null) =>
        new ScheduleExamCommandHandler(
                _fixture.Exams, _fixture.Groups, _fixture.Templates, _fixture.Examiners, new SchoolSettingsProvider(_fixture.Settings),
                caller ?? _fixture.Instructor, TestData.Clock())
            .Handle(
                new ScheduleExamCommand(_fixture.Group.Id, kind, time ?? _time, templateId, examinerId, minutes),
                TestContext.Current.CancellationToken);

    private Task<Result> Assign(Guid examId, Guid? examinerId, FakeCurrentUser? caller = null) =>
        new AssignExaminerCommandHandler(
                _fixture.CreateAccess(caller ?? _fixture.Instructor), _fixture.Examiners, caller ?? _fixture.Instructor, TestData.Clock())
            .Handle(new AssignExaminerCommand(examId, examinerId, 90), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Schedule_WithoutAnExaminer_TakesTheCallerForTheoryAndTheDurationOfTheSettings()
    {
        _fixture.Settings.Settings!.UpdateExamDurations(40, 150);

        await Schedule(ExamKind.Theory, _fixture.Template.Id);
        await Schedule(ExamKind.Practice, null);

        _fixture.Exams.Items.Select(exam => (exam.ExaminerId, exam.DurationMinutes))
            .Should().BeEquivalentTo([(_fixture.Instructor.UserId, 40), ((Guid?)null, 150)]);
    }

    [Fact]
    public async Task Schedule_WithAnExaminer_ChecksTheirRole()
    {
        var driving = _fixture.SeedStaff("driving@example.com", UserRole.DrivingInstructor);

        (await Schedule(ExamKind.Theory, _fixture.Template.Id, examinerId: driving.UserId)).Error
            .Should().Be(ApplicationErrors.Exam.ExaminerNotSuitable);
        (await Schedule(ExamKind.Practice, null, examinerId: driving.UserId, minutes: 60)).IsSuccess.Should().BeTrue();

        var exam = _fixture.Exams.Items.Should().ContainSingle().Which;
        exam.ExaminerId.Should().Be(driving.UserId);
        exam.DurationMinutes.Should().Be(60);
    }

    [Fact]
    public async Task AssignExaminer_ByTheInstructorOrTheOffice_ButNotByAnotherInstructor()
    {
        var driving = _fixture.SeedStaff("driving@example.com", UserRole.DrivingInstructor);
        var exam = _fixture.SeedExam(ExamKind.Practice);

        (await Assign(exam.Id, driving.UserId, FakeCurrentUser.SignedIn(UserRole.TheoryInstructor))).Error
            .Should().Be(ApplicationErrors.NotFound<Exam>());
        (await Assign(exam.Id, _fixture.Instructor.UserId)).Error.Should().Be(ApplicationErrors.Exam.ExaminerNotSuitable);
        (await Assign(exam.Id, driving.UserId, FakeCurrentUser.SignedIn(UserRole.Manager))).IsSuccess.Should().BeTrue();
        exam.ExaminerId.Should().Be(driving.UserId);
        exam.DurationMinutes.Should().Be(90);
        (await Assign(exam.Id, null)).IsSuccess.Should().BeTrue();
        exam.ExaminerId.Should().BeNull();
    }

    [Fact]
    public async Task Examiners_AreReadByTheRoleOfTheKind()
    {
        ExaminerItem person = new(Guid.CreateVersion7(), "Ivanov Ivan");
        FakeExamQueries queries = new() { Examiners = [person] };

        var choice = await new GetExaminersQueryHandler(
                queries, _fixture.Groups, new SchoolSettingsProvider(_fixture.Settings), _fixture.Instructor)
            .Handle(new GetExaminersQuery(_fixture.Group.Id, ExamKind.Practice), TestContext.Current.CancellationToken);

        choice.Value.Instructors.Should().Equal(person);
        choice.Value.DurationMinutes.Should().Be(SchoolSettings.DefaultPracticeExamMinutes);
        queries.ExaminerRole.Should().Be(UserRole.DrivingInstructor);
    }

    [Fact]
    public async Task Schedule_TheoryExamWithATemplate_SchedulesItAndNotifiesTheGroup()
    {
        var result = await Schedule(ExamKind.Theory, _fixture.Template.Id);

        var exam = _fixture.Exams.Items.Should().ContainSingle().Which;
        exam.Id.Should().Be(result.Value);
        exam.TestTemplateId.Should().Be(_fixture.Template.Id);
        exam.ScheduledAtUtc.Should().Be(_time);
        exam.DomainEvents.Should().ContainSingle(domainEvent => domainEvent is ExamScheduledDomainEvent);
    }

    [Fact]
    public async Task Schedule_PracticeExamWithoutATemplate_Succeeds()
    {
        var result = await Schedule(ExamKind.Practice, null);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Schedule_TheoryExamWithoutATemplate_ReturnsTemplateRequired()
    {
        var result = await Schedule(ExamKind.Theory, null);

        result.Error.Should().Be(DomainErrors.Exam.TemplateRequired);
    }

    [Fact]
    public async Task Schedule_UnknownTemplate_ReturnsTestTemplateNotFound()
    {
        var result = await Schedule(ExamKind.Theory, Guid.CreateVersion7());

        result.Error.Should().Be(ApplicationErrors.NotFound<TestTemplate>());
    }

    [Fact]
    public async Task Schedule_GroupOfAnotherInstructor_ReturnsStudyGroupNotFound()
    {
        var result = await Schedule(ExamKind.Practice, null, FakeCurrentUser.SignedIn(UserRole.TheoryInstructor));

        result.Error.Should().Be(ApplicationErrors.NotFound<StudyGroup>());
        _fixture.Exams.Items.Should().BeEmpty();
    }

    [Fact]
    public void ScheduleValidator_UndefinedKindAndLocalTime_ReportsBoth()
    {
        var command = new ScheduleExamCommand(_fixture.Group.Id, (ExamKind)99, DateTime.SpecifyKind(_time, DateTimeKind.Local));

        var codes = new ScheduleExamCommandValidator().Validate(command).Errors.Select(failure => failure.ErrorCode);

        codes.Should().Equal(DomainErrors.Exam.KindNotDefined.Code, DomainErrors.TimeInterval.NotUtc.Code);
    }

    [Fact]
    public async Task Reschedule_ByTheResponsibleInstructor_MovesTheExam()
    {
        var exam = _fixture.SeedExam();
        var newTime = _time.AddDays(1);

        var result = await new RescheduleExamCommandHandler(_fixture.CreateAccess(_fixture.Instructor), TestData.Clock())
            .Handle(new RescheduleExamCommand(exam.Id, newTime), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        exam.ScheduledAtUtc.Should().Be(newTime);
    }

    [Fact]
    public async Task Reschedule_ByAnotherInstructor_ReturnsExamNotFound()
    {
        var exam = _fixture.SeedExam();

        var result = await new RescheduleExamCommandHandler(
                _fixture.CreateAccess(FakeCurrentUser.SignedIn(UserRole.TheoryInstructor)), TestData.Clock())
            .Handle(new RescheduleExamCommand(exam.Id, _time.AddDays(1)), TestContext.Current.CancellationToken);

        result.Error.Should().Be(ApplicationErrors.NotFound<Exam>());
        exam.ScheduledAtUtc.Should().Be(_time);
    }

    [Fact]
    public async Task Cancel_ScheduledExam_CancelsItWithTheReason()
    {
        var exam = _fixture.SeedExam(ExamKind.Practice);

        var result = await new CancelExamCommandHandler(_fixture.CreateAccess(_fixture.Instructor), TestData.Clock())
            .Handle(new CancelExamCommand(exam.Id, "Examiner is ill"), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        exam.Status.Should().Be(ExamStatus.Cancelled);
        exam.CancellationReason.Should().Be("Examiner is ill");
    }
}
