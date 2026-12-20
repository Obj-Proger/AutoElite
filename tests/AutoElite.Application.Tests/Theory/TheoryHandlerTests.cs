using AutoElite.Application.Theory;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Theory;

public sealed class TheoryHandlerTests
{
    private static readonly DateOnly _monday = new(2026, 3, 2);

    private readonly TheoryFixture _fixture = new();

    private GroupSchedulePlan MondaysAndWednesdays() =>
        new(_fixture.Group.Id, [DayOfWeek.Monday, DayOfWeek.Wednesday], new TimeOnly(18, 0), 2, LessonFormat.InPerson, null, _monday, null);

    private static IEnumerable<(Guid TopicId, int FirstHour, int LastHour)> PartsOf(IEnumerable<LessonPartItem> parts) =>
        parts.Select(part => (part.TopicId, part.FirstHour, part.LastHour));

    [Fact]
    public async Task PreviewSchedule_LaysTheTopicsOverTheTemplateAndSkipsDaysOff()
    {
        _fixture.Days.Seed(NonWorkingDay.Create(new DateOnly(2026, 3, 4), null, "Holiday").Value);

        var result = await _fixture.Send(_fixture.Instructor, new PreviewGroupScheduleQuery(MondaysAndWednesdays()));

        var preview = result.Value;
        preview.Lessons.Select(lesson => lesson.Date).Should().Equal(_monday, new DateOnly(2026, 3, 9), new DateOnly(2026, 3, 11));
        preview.SkippedDays.Should().ContainSingle().Which.Date.Should().Be(new DateOnly(2026, 3, 4));
        PartsOf(preview.Lessons[1].Parts).Should().Equal((_fixture.Markings, 1, 1), (_fixture.Junctions, 1, 1));
        preview.LaidHours.Should().Be(5);
        preview.PlannedHours.Should().Be(5);
        preview.LessonMinutes.Should().Be(100);
        preview.HasConflicts.Should().BeFalse();
        _fixture.Lessons.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task PreviewSchedule_InstructorOfAnotherGroup_IsNotFound()
    {
        var result = await _fixture.Send(_fixture.OtherInstructor, new PreviewGroupScheduleQuery(MondaysAndWednesdays()));

        result.Error.Code.Should().Be("StudyGroup.NotFound");
    }

    [Fact]
    public async Task ApplySchedule_SchedulesTheLessonsAndKeepsTheTemplate()
    {
        var result = await _fixture.Send(_fixture.Instructor, new ApplyGroupScheduleCommand(MondaysAndWednesdays()));

        result.IsSuccess.Should().BeTrue();
        _fixture.Lessons.Items.Should().HaveCount(3).And.OnlyContain(lesson => lesson.GroupId == _fixture.Group.Id);
        _fixture.Lessons.Items.Sum(lesson => lesson.AcademicHours).Should().Be(5);
        _fixture.Group.Template!.Days.Should().Equal(DayOfWeek.Monday, DayOfWeek.Wednesday);
    }

    [Fact]
    public async Task ApplySchedule_InstructorBusyAtThatTime_IsRefusedWithTheConflicts()
    {
        var busy = TheoryLesson.Schedule(
                _fixture.OtherGroup, _fixture.Course, [TheoryFixture.Part(_fixture.Signs, 1, 1)], _fixture.Instructor.UserId!.Value,
                TimeInterval.Create(new DateTime(2026, 3, 2, 15, 30, 0, DateTimeKind.Utc), new DateTime(2026, 3, 2, 16, 15, 0, DateTimeKind.Utc)).Value,
                LessonSetting.InPerson, TestData.Now)
            .Value;
        _fixture.Lessons.Seed(busy);

        var preview = await _fixture.Send(_fixture.Instructor, new PreviewGroupScheduleQuery(MondaysAndWednesdays()));
        var result = await _fixture.Send(_fixture.Instructor, new ApplyGroupScheduleCommand(MondaysAndWednesdays()));

        preview.Value.Lessons[0].Conflicts.Should().ContainSingle().Which.Kind.Should().Be(ScheduleConflictKind.Instructor);
        result.Error.Should().Be(ApplicationErrors.Theory.PlanHasConflicts);
        _fixture.Lessons.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task CancelWithShift_MovesTheTopicsOnAndAddsALessonByTheTemplate()
    {
        (await _fixture.Send(_fixture.Instructor, new ApplyGroupScheduleCommand(MondaysAndWednesdays()))).IsSuccess.Should().BeTrue();
        var lessons = _fixture.Lessons.Items.OrderBy(lesson => lesson.Time.StartUtc).ToList();
        var change = new TheoryLessonChange(lessons[0].Id, LessonChangeKind.Cancel, ShiftTopics: true, Reason: "Instructor is ill");

        var preview = (await _fixture.Send(_fixture.Instructor, new PreviewTheoryLessonChangeQuery(change))).Value;
        var applied = await _fixture.Send(_fixture.Instructor, new ChangeTheoryLessonCommand(change));

        // The last lesson of the schedule is one hour long, so the second hour of the junctions moves to a lesson added by the template.
        preview.Added.Should().ContainSingle().Which.Date.Should().Be(new DateOnly(2026, 3, 11));
        PartsOf(preview.Added[0].Parts).Should().Equal((_fixture.Junctions, 1, 2));
        PartsOf(preview.Shifted.Single(item => item.LessonId == lessons[1].Id).After).Should().Equal((_fixture.Signs, 1, 2));
        applied.IsSuccess.Should().BeTrue();
        lessons[0].Status.Should().Be(TheoryLessonStatus.Cancelled);
        lessons[1].Parts.Should().Equal(TheoryFixture.Part(_fixture.Signs, 1, 2));
        lessons[2].Parts.Should().Equal(TheoryFixture.Part(_fixture.Markings, 1, 1));
        _fixture.Lessons.Items.Where(lesson => lesson.Status == TheoryLessonStatus.Scheduled).Sum(lesson => lesson.AcademicHours).Should().Be(5);
    }

    [Fact]
    public async Task SelfStudy_PassedCheckOfAMissedTopic_CountsTheTopic()
    {
        var held = _fixture.SeedHeldLesson(_fixture.Group, TestData.Now.AddDays(-6), TheoryFixture.Part(_fixture.Signs, 1, 2));
        held.MarkAttendance(_fixture.Group, _fixture.Member, false, null, _fixture.Instructor.UserId!.Value, TestData.Now).IsSuccess.Should().BeTrue();
        var questions = _fixture.SeedQuestions(_fixture.Signs, 10);

        var before = (await _fixture.Send(_fixture.Student, new GetMyTheoryQuery(_fixture.Member.Id))).Value;
        var check = (await _fixture.Send(_fixture.Student, new StartTopicCheckCommand(_fixture.Member.Id, _fixture.Signs))).Value;
        var answers = check.Questions
            .Select(question => new TopicCheckAnswer(question.QuestionId, questions.Single(item => item.Id == question.QuestionId).CorrectOption.Id))
            .ToList();
        var result = (await _fixture.Send(_fixture.Student, new SubmitTopicCheckCommand(check.CheckId, answers))).Value;
        var after = (await _fixture.Send(_fixture.Student, new GetMyTheoryQuery(_fixture.Member.Id))).Value;

        before.Topics.Single(topic => topic.TopicId == _fixture.Signs).State.Should().Be(TopicState.Missed);
        check.Questions.Should().HaveCount(10);
        result.Passed.Should().BeTrue();
        _fixture.Credits.Items.Should().ContainSingle().Which.Kind.Should().Be(TopicCreditKind.SelfStudy);
        after.Topics.Single(topic => topic.TopicId == _fixture.Signs).State.Should().Be(TopicState.Credited);
        after.CountedHours.Should().Be(2);
    }

    [Fact]
    public async Task StartCheck_TopicNotMissed_IsRefused()
    {
        _fixture.SeedQuestions(_fixture.Signs, 10);

        var result = await _fixture.Send(_fixture.Student, new StartTopicCheckCommand(_fixture.Member.Id, _fixture.Signs));

        result.IsFailure.Should().BeTrue();
        _fixture.Checks.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Transfer_TopicsTheNewGroupWentThrough_BecomeADebt()
    {
        _fixture.SeedHeldLesson(_fixture.OtherGroup, TestData.Now.AddDays(-5), TheoryFixture.Part(_fixture.Signs, 1, 2));

        var preview = (await _fixture.Send(_fixture.Administrator, new PreviewTransferQuery(_fixture.Member.Id, _fixture.OtherGroup.Id))).Value;
        var result = await _fixture.Send(_fixture.Administrator, new TransferStudentCommand(_fixture.Member.Id, _fixture.OtherGroup.Id));

        preview.NewDebt.Should().ContainSingle().Which.Should().Be(new TransferDebtItem(_fixture.Signs, "Road signs", 2));
        preview.Debt.Should().Equal(preview.NewDebt);
        result.IsSuccess.Should().BeTrue();
        _fixture.OtherGroup.Enrollments.Should().ContainSingle(enrollment => enrollment.IsCurrent)
            .Which.TransferredFromGroupId.Should().Be(_fixture.Group.Id);
        _fixture.Group.Enrollments.Should().NotContain(enrollment => enrollment.IsCurrent);
    }

    [Fact]
    public async Task Transfer_TheoryInstructor_IsForbidden()
    {
        var result = await _fixture.Send(_fixture.Instructor, new TransferStudentCommand(_fixture.Member.Id, _fixture.OtherGroup.Id));

        result.IsFailure.Should().BeTrue();
        _fixture.Group.Enrollments.Should().Contain(enrollment => enrollment.IsCurrent);
    }

    [Fact]
    public async Task AddMaterial_FileOfAnotherTopic_IsRefused()
    {
        var owner = EntityReference.Create(EntityKind.CourseTopic, _fixture.Markings).Value;
        var document = Document.Attach(owner, "signs.pdf", "application/pdf", 3, "documents/signs", null, _fixture.Instructor.UserId!.Value, TestData.Now).Value;
        _fixture.Documents.Seed(document);
        var input = new TopicMaterialInput(MaterialKind.File, "Signs", null, null, document.Id, 10);

        var wrong = await _fixture.Send(_fixture.Instructor, new AddTopicMaterialCommand(_fixture.Course.Id, _fixture.Signs, input));
        var right = await _fixture.Send(_fixture.Instructor, new AddTopicMaterialCommand(_fixture.Course.Id, _fixture.Markings, input));

        wrong.Error.Should().Be(ApplicationErrors.Theory.DocumentNotOfTopic);
        right.IsSuccess.Should().BeTrue();
        _fixture.Materials.Items.Should().ContainSingle().Which.Position.Should().Be(1);
    }

    [Fact]
    public async Task MaterialFile_StudentReadsItOnlyOnceTheTopicIsOpen()
    {
        var owner = EntityReference.Create(EntityKind.CourseTopic, _fixture.Markings).Value;
        var document = Document.Attach(owner, "marks.pdf", "application/pdf", 3, "documents/marks", null, _fixture.Instructor.UserId!.Value, TestData.Now).Value;
        _fixture.Documents.Seed(document);
        var input = new TopicMaterialInput(MaterialKind.File, "Markings", null, null, document.Id, null);
        (await _fixture.Send(_fixture.Instructor, new AddTopicMaterialCommand(_fixture.Course.Id, _fixture.Markings, input))).IsSuccess.Should().BeTrue();

        var closed = await _fixture.Resolve<TopicMaterialAccess>(_fixture.Student).IsOpenToStudentAsync(document, TestContext.Current.CancellationToken);
        (await _fixture.Send(_fixture.Instructor, new OpenGroupTopicsCommand(_fixture.Group.Id, [_fixture.Markings]))).IsSuccess.Should().BeTrue();
        var open = await _fixture.Resolve<TopicMaterialAccess>(_fixture.Student).IsOpenToStudentAsync(document, TestContext.Current.CancellationToken);
        var stranger = _fixture.SeedContract("stranger@example.com");
        var strangerCaller = new FakeCurrentUser { UserId = stranger.StudentId, Roles = new HashSet<UserRole> { UserRole.Student } };
        var notInGroup = await _fixture.Resolve<TopicMaterialAccess>(strangerCaller).IsOpenToStudentAsync(document, TestContext.Current.CancellationToken);

        closed.Should().BeFalse();
        open.Should().BeTrue();
        notInGroup.Should().BeFalse();
    }

    [Fact]
    public async Task GroupTheory_CountsHeldScheduledAndUnscheduledHoursPerTopic()
    {
        var held = _fixture.SeedHeldLesson(_fixture.Group, TestData.Now.AddDays(-6), TheoryFixture.Part(_fixture.Signs, 1, 2));
        held.MarkAttendance(_fixture.Group, _fixture.Member, true, null, _fixture.Instructor.UserId!.Value, TestData.Now).IsSuccess.Should().BeTrue();

        var details = (await _fixture.Send(_fixture.Instructor, new GetGroupTheoryQuery(_fixture.Group.Id))).Value;

        details.Members.Should().ContainSingle().Which.CountedHours.Should().Be(2);
        details.Topics.Single(topic => topic.TopicId == _fixture.Signs).HeldHours.Should().Be(2);
        details.Topics.Single(topic => topic.TopicId == _fixture.Junctions).UnscheduledHours.Should().Be(2);
    }

    [Fact]
    public async Task GuestCandidates_StudentsOfOtherGroups_WithThoseWhoMissedTheTopicFirst()
    {
        var classmate = _fixture.SeedContract("classmate@example.com");
        _fixture.Group.Enroll(classmate, TestData.Now.AddDays(-30)).IsSuccess.Should().BeTrue();
        var held = _fixture.SeedHeldLesson(_fixture.Group, TestData.Now.AddDays(-6), TheoryFixture.Part(_fixture.Signs, 1, 2));
        held.MarkAttendance(_fixture.Group, _fixture.Member, false, null, _fixture.Instructor.UserId!.Value, TestData.Now).IsSuccess.Should().BeTrue();
        held.MarkAttendance(_fixture.Group, classmate, true, null, _fixture.Instructor.UserId!.Value, TestData.Now).IsSuccess.Should().BeTrue();
        var guestOf = _fixture.SeedHeldLesson(_fixture.OtherGroup, TestData.Now.AddDays(3), TheoryFixture.Part(_fixture.Signs, 1, 2));

        var result = await _fixture.Send(_fixture.Administrator, new GetLessonGuestCandidatesQuery(guestOf.Id));

        result.Value.Select(candidate => candidate.ContractId).Should().Equal(_fixture.Member.Id, classmate.Id);
        result.Value[0].MissedTopics.Should().Equal("Road signs");
        result.Value[0].GroupName.Should().Be(_fixture.Group.Name);
        result.Value[1].MissedTopics.Should().BeEmpty();
    }
}
