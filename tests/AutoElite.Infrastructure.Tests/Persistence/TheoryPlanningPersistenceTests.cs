using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Persistence.Queries;
using AutoElite.Infrastructure.Persistence.Repositories;

namespace AutoElite.Infrastructure.Tests.Persistence;

public sealed class TheoryPlanningPersistenceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly DateTime _lessonDay = new(2026, 5, 4, 0, 0, 0, DateTimeKind.Utc);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static DateTime Now => FixedClock.Default.UtcNow;

    private static TimeInterval Hours(int fromHour, int toHour, int day = 0) =>
        TimeInterval.Create(_lessonDay.AddDays(day).AddHours(fromHour), _lessonDay.AddDays(day).AddHours(toHour)).Value;

    private async Task SaveAsync(params object[] records)
    {
        await using var context = database.CreateContext();
        context.AddRange(records);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
    }

    /// <summary>A branch with a classroom, a course of two planned topics, and a group of it with one member.</summary>
    private async Task<Scene> SceneAsync()
    {
        var branch = TrainingRecords.NewBranch();
        var classroom = Classroom.Create(branch.Id, $"Аудитория {Guid.NewGuid():N}"[..20], 12).Value;
        var instructor = TrainingRecords.Person("Лекторов");
        var student = TrainingRecords.Person("Учеников");
        var course = TrainingRecords.NewCourse();
        var signs = course.AddTopic("Дорожные знаки", null).Value.Id;
        var markings = course.AddTopic("Разметка", null).Value.Id;
        course.PlanTopic(signs, 3, []).IsSuccess.Should().BeTrue();
        course.PlanTopic(markings, 1, []).IsSuccess.Should().BeTrue();
        var contract = TrainingRecords.NewContract(TrainingRecords.Number(), student, course);
        var group = TrainingRecords.NewGroup(course, instructor, branch.Id);
        group.Enroll(contract, Now).IsSuccess.Should().BeTrue();
        await SaveAsync(branch, classroom, instructor, student, course, contract, group);

        return new Scene(branch, classroom, instructor, course, signs, markings, contract, group);
    }

    private static TheoryLesson Lesson(Scene scene, TimeInterval time, LessonSetting? setting = null, params LessonTopicPart[] parts) =>
        TheoryLesson.Schedule(
                scene.Group, scene.Course, parts.Length == 0 ? [Part(scene.Signs, 1, 2)] : parts, scene.Instructor.Id, time,
                setting ?? LessonSetting.InPerson, Now)
            .Value;

    private static LessonTopicPart Part(Guid topicId, int firstHour, int lastHour) => LessonTopicPart.Create(topicId, firstHour, lastHour).Value;

    [Fact]
    public async Task Save_LessonOfTwoTopicsOnline_KeepsItsPartsAndSetting()
    {
        var scene = await SceneAsync();
        var lesson = Lesson(
            scene, Hours(9, 12), new LessonSetting(LessonFormat.Online, null, "https://meet.example.org/b1"),
            Part(scene.Signs, 3, 3), Part(scene.Markings, 1, 1));
        await SaveAsync(lesson);

        await using var context = database.CreateContext();
        var loaded = await new TheoryLessonRepository(context).GetByIdAsync(lesson.Id, CancellationToken);

        loaded!.Parts.Should().Equal(Part(scene.Signs, 3, 3), Part(scene.Markings, 1, 1));
        loaded.AcademicHours.Should().Be(2);
        loaded.Format.Should().Be(LessonFormat.Online);
        loaded.VideoLink.Should().Be("https://meet.example.org/b1");
        (await new CourseRepository(context).IsTopicInUseAsync(scene.Markings, CancellationToken)).Should().BeTrue();
    }

    [Fact]
    public async Task Save_LessonInABusyClassroom_IsRejectedByTheDatabase()
    {
        var scene = await SceneAsync();
        var otherInstructor = TrainingRecords.Person("Другов");
        var other = TrainingRecords.NewGroup(scene.Course, otherInstructor, scene.Branch.Id);
        await SaveAsync(otherInstructor, other);
        var inClassroom = new LessonSetting(LessonFormat.InPerson, scene.Classroom.Id);
        await SaveAsync(Lesson(scene, Hours(9, 11, day: 1), inClassroom));

        var save = () => SaveAsync(TheoryLesson.Schedule(
                other, scene.Course, [Part(scene.Signs, 1, 1)], otherInstructor.Id, Hours(10, 12, day: 1), inClassroom, Now)
            .Value);

        await save.Should().ThrowAsync<ConcurrencyConflictException>();
    }

    [Fact]
    public async Task Save_ReplacingALessonByAnotherAtTheSameTime_IsAcceptedInOneSave()
    {
        var scene = await SceneAsync();
        var old = Lesson(scene, Hours(9, 11, day: 2));
        await SaveAsync(old);

        await using (var context = database.CreateContext())
        {
            var lessons = new TheoryLessonRepository(context);
            lessons.Remove((await lessons.GetByIdAsync(old.Id, CancellationToken))!);
            lessons.Add(Lesson(scene, Hours(9, 11, day: 2), null, Part(scene.Signs, 1, 1), Part(scene.Markings, 1, 1)));
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await using var reader = database.CreateContext();
        var left = await new TheoryLessonRepository(reader).GetOfGroupAsync(scene.Group.Id, CancellationToken);
        left.Should().ContainSingle().Which.Parts.Should().HaveCount(2);
    }

    [Fact]
    public async Task Save_GroupTemplateOpeningsAndTransfer_AreKept()
    {
        var scene = await SceneAsync();
        var target = TrainingRecords.NewGroup(scene.Course, scene.Instructor, scene.Branch.Id);
        await SaveAsync(target);

        await using (var context = database.CreateContext())
        {
            var groups = new StudyGroupRepository(context);
            var contracts = new ContractRepository(context);
            var from = (await groups.GetByIdAsync(scene.Group.Id, CancellationToken))!;
            var to = (await groups.GetByIdAsync(target.Id, CancellationToken))!;
            var contract = (await contracts.GetByIdAsync(scene.Contract.Id, CancellationToken))!;
            var template = GroupScheduleTemplate.Create(
                [DayOfWeek.Monday, DayOfWeek.Wednesday], new TimeOnly(9, 0), 2, LessonFormat.InPerson, scene.Classroom.Id).Value;
            to.SetTemplate(template).IsSuccess.Should().BeTrue();
            to.OpenTopics(scene.Course, [scene.Signs], scene.Instructor.Id, Now).IsSuccess.Should().BeTrue();
            from.Withdraw(contract.Id, Now).IsSuccess.Should().BeTrue();
            to.Enroll(contract, Now, from.Id).IsSuccess.Should().BeTrue();
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await using var reader = database.CreateContext();
        var loaded = (await new StudyGroupRepository(reader).GetByIdAsync(target.Id, CancellationToken))!;
        loaded.Template!.Days.Should().Equal(DayOfWeek.Monday, DayOfWeek.Wednesday);
        loaded.Template.StartTime.Should().Be(new TimeOnly(9, 0));
        loaded.Template.ClassroomId.Should().Be(scene.Classroom.Id);
        loaded.IsOpened(scene.Signs).Should().BeTrue();
        loaded.Enrollments.Should().ContainSingle().Which.TransferredFromGroupId.Should().Be(scene.Group.Id);
        (await new StudyGroupRepository(reader).GetOfContractsAsync([scene.Contract.Id], CancellationToken))
            .Select(group => group.Id).Should().BeEquivalentTo([scene.Group.Id, target.Id]);
    }

    [Fact]
    public async Task Save_GuestCreditAndCheck_AreReadBack()
    {
        var scene = await SceneAsync();
        var guestStudent = TrainingRecords.Person("Гостев");
        var guestContract = TrainingRecords.NewContract(TrainingRecords.Number(), guestStudent, scene.Course);
        var lesson = Lesson(scene, Hours(9, 11, day: 3));
        lesson.AddGuest(scene.Group, guestContract, guestStudent.Id, Now).IsSuccess.Should().BeTrue();
        var questionId = Guid.CreateVersion7();
        var check = TopicCheck.Start(guestContract, scene.Markings, [questionId], Now).Value;
        var credit = TopicCredit.Individual(guestContract, scene.Course, scene.Signs, new DateOnly(2026, 5, 6), "Разобрали", scene.Instructor.Id).Value;
        await SaveAsync(guestStudent, guestContract, lesson, check, credit);

        await using var context = database.CreateContext();
        (await new TheoryLessonRepository(context).GetWithGuestsAsync([guestContract.Id], CancellationToken))
            .Should().ContainSingle().Which.Id.Should().Be(lesson.Id);
        (await new TopicCreditRepository(context).GetOfContractsAsync([guestContract.Id], CancellationToken))
            .Should().ContainSingle().Which.Should().Match<TopicCredit>(found =>
                found.TopicId == scene.Signs && found.Kind == TopicCreditKind.Individual && found.Comment == "Разобрали");
        (await new TopicCheckRepository(context).GetLatestAsync(guestContract.Id, scene.Markings, CancellationToken))!
            .QuestionIds.Should().Equal(questionId);

        var details = await new TheoryLessonQueries(context).GetDetailsAsync(lesson.Id, CancellationToken);
        details!.Participants.Should().Contain(participant => participant.ContractId == guestContract.Id && participant.IsGuest);
        details.Parts.Should().ContainSingle().Which.Should().Be(new Application.Theory.LessonPartItem(scene.Signs, "Дорожные знаки", 1, 2, 3));
        details.AcademicHours.Should().Be(2);
    }

    [Fact]
    public async Task Save_ClassroomsAndDaysOff_AreFoundByBranchAndPeriod()
    {
        var scene = await SceneAsync();
        var holidays = NonWorkingDay.Create(new DateOnly(2031, 1, 1), new DateOnly(2031, 1, 8), "Новогодние").Value;
        await SaveAsync(holidays);

        await using var context = database.CreateContext();
        var classrooms = new ClassroomRepository(context);
        (await classrooms.GetAllAsync(scene.Branch.Id, CancellationToken)).Should().ContainSingle().Which.Id.Should().Be(scene.Classroom.Id);
        (await classrooms.NameTakenAsync(scene.Branch.Id, scene.Classroom.Name.ToUpperInvariant(), null, CancellationToken)).Should().BeTrue();
        (await classrooms.NameTakenAsync(scene.Branch.Id, scene.Classroom.Name, scene.Classroom.Id, CancellationToken)).Should().BeFalse();
        var days = new NonWorkingDayRepository(context);
        (await days.GetAsync(new DateOnly(2031, 1, 5), new DateOnly(2031, 1, 20), CancellationToken))
            .Should().ContainSingle().Which.Name.Should().Be("Новогодние");
        (await days.GetAsync(new DateOnly(2031, 1, 9), new DateOnly(2031, 1, 20), CancellationToken)).Should().BeEmpty();
    }

    private sealed record Scene(
        Branch Branch,
        Classroom Classroom,
        User Instructor,
        Course Course,
        Guid Signs,
        Guid Markings,
        Contract Contract,
        StudyGroup Group);
}
