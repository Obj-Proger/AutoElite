using AutoElite.Application.AccessLog;
using AutoElite.Application.Common.Abstractions;
using AutoElite.Application.Permissions;
using AutoElite.Application.Questions;
using AutoElite.Application.Settings;
using AutoElite.Application.TestSessions;
using AutoElite.Application.Theory;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Theory;

/// <summary>
/// A course of three planned topics (2 + 1 + 2 academic hours), two groups of it with their instructors, and a student
/// in the first group; requests run through the real pipeline with in-memory repositories.
/// </summary>
internal sealed class TheoryFixture
{
    public TheoryFixture()
    {
        Settings.Settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value);
        Signs = Course.AddTopic("Road signs", null).Value.Id;
        Markings = Course.AddTopic("Road markings", null).Value.Id;
        Junctions = Course.AddTopic("Junctions", null).Value.Id;
        Course.PlanTopic(Signs, 2, []).IsSuccess.Should().BeTrue();
        Course.PlanTopic(Markings, 1, []).IsSuccess.Should().BeTrue();
        Course.PlanTopic(Junctions, 2, []).IsSuccess.Should().BeTrue();
        Courses.Seed(Course);

        var instructor = TestData.NewUser("lector@example.com");
        var other = TestData.NewUser("other@example.com");
        Users.Seed(instructor);
        Users.Seed(other);
        Instructor = new FakeCurrentUser { UserId = instructor.Id, Roles = new HashSet<UserRole> { UserRole.TheoryInstructor } };
        OtherInstructor = new FakeCurrentUser { UserId = other.Id, Roles = new HashSet<UserRole> { UserRole.TheoryInstructor } };

        Group = StudyGroup.Create("B-1", Course, instructor.Id, null, new DateOnly(2026, 2, 1), new DateOnly(2026, 6, 30), 20).Value;
        OtherGroup = StudyGroup.Create("B-2", Course, other.Id, null, new DateOnly(2026, 2, 1), new DateOnly(2026, 6, 30), 20).Value;
        Groups.Seed(Group);
        Groups.Seed(OtherGroup);

        Member = SeedContract("member@example.com");
        Group.Enroll(Member, TestData.Now.AddDays(-30)).IsSuccess.Should().BeTrue();
        Student = new FakeCurrentUser { UserId = Member.StudentId, Roles = new HashSet<UserRole> { UserRole.Student } };
    }

    public FakeSchoolSettingsRepository Settings { get; } = new();

    public FakeCourseRepository Courses { get; } = new();

    public FakeStudyGroupRepository Groups { get; } = new();

    public FakeTheoryLessonRepository Lessons { get; } = new();

    public FakeContractRepository Contracts { get; } = new();

    public FakeUserRepository Users { get; } = new();

    public FakeBranchRepository Branches { get; } = new();

    public FakeClassroomRepository Classrooms { get; } = new();

    public FakeNonWorkingDayRepository Days { get; } = new();

    public FakeTopicMaterialRepository Materials { get; } = new();

    public FakeTopicCreditRepository Credits { get; } = new();

    public FakeTopicCheckRepository Checks { get; } = new();

    public FakeDocumentRepository Documents { get; } = new();

    public FakeQuestionRepository Questions { get; } = new();

    public FakeQuestionPicker Picker { get; } = new();

    public FakeUnitOfWork UnitOfWork { get; } = new();

    public Course Course { get; } = TestData.NewCourse();

    public Guid Signs { get; }

    public Guid Markings { get; }

    public Guid Junctions { get; }

    public StudyGroup Group { get; }

    public StudyGroup OtherGroup { get; }

    public Contract Member { get; }

    public FakeCurrentUser Instructor { get; }

    public FakeCurrentUser OtherInstructor { get; }

    public FakeCurrentUser Student { get; }

    public FakeCurrentUser Administrator { get; } = TestData.Administrator();

    public TimeProvider Clock { get; set; } = TestData.Clock();

    public Contract SeedContract(string email)
    {
        var student = TestData.NewUser(email);
        Users.Seed(student);
        var contract = Contract.Create(
                $"AE-{Contracts.Items.Count + 1}", student, Course, Course.Price, Transmission.Manual, null,
                new DateOnly(2026, 2, 1), new DateOnly(2026, 6, 30), TestData.Now.AddDays(-30))
            .Value;
        Contracts.Seed(contract);

        return contract;
    }

    /// <summary>Seeds a lesson that started before the current time, as if scheduled a month ago.</summary>
    public TheoryLesson SeedHeldLesson(StudyGroup group, DateTime startUtc, params LessonTopicPart[] parts)
    {
        var lesson = TheoryLesson.Schedule(
                group, Course, parts, group.TheoryInstructorId, TimeInterval.Create(startUtc, startUtc.AddMinutes(100)).Value,
                LessonSetting.InPerson, TestData.Now.AddDays(-60))
            .Value;
        Lessons.Seed(lesson);

        return lesson;
    }

    public static LessonTopicPart Part(Guid topicId, int firstHour, int lastHour) => LessonTopicPart.Create(topicId, firstHour, lastHour).Value;

    /// <summary>Seeds questions of a topic into the bank and the repository.</summary>
    public IReadOnlyList<Question> SeedQuestions(Guid topicId, int count)
    {
        List<Question> questions = [];
        for (var index = 0; index < count; index++)
        {
            var question = Question.Create(
                    $"Question {topicId:N} {index}", null, topicId, [LicenseCategory.B], QuestionSource.School, null,
                    [new AnswerOptionDraft("Right", true), new AnswerOptionDraft("Wrong", false)])
                .Value;
            Picker.Bank.Add(question);
            Questions.Seed(question);
            questions.Add(question);
        }

        return questions;
    }

    public Task<Result<T>> Send<T>(FakeCurrentUser caller, IRequest<Result<T>> request) =>
        Provider(caller).GetRequiredService<IDispatcher>().Send(request, TestContext.Current.CancellationToken);

    public Task<Result> Send(FakeCurrentUser caller, IRequest<Result> request) =>
        Provider(caller).GetRequiredService<IDispatcher>().Send(request, TestContext.Current.CancellationToken);

    public T Resolve<T>(FakeCurrentUser caller)
        where T : notnull => Provider(caller).GetRequiredService<T>();

    private ServiceProvider Provider(FakeCurrentUser caller)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<ICurrentUser>(caller);
        services.AddSingleton<IUnitOfWork>(UnitOfWork);
        services.AddSingleton<IRolePermissionRepository>(new FakeRolePermissionRepository());
        services.AddSingleton<IAccessLog>(new FakeAccessLog());
        services.AddSingleton(typeof(ILogger<>), typeof(ListLogger<>));
        services.AddSingleton<ISchoolSettingsRepository>(Settings);
        services.AddSingleton<AutoElite.Application.Courses.ICourseRepository>(Courses);
        services.AddSingleton<AutoElite.Application.StudyGroups.IStudyGroupRepository>(Groups);
        services.AddSingleton<AutoElite.Application.TheoryLessons.ITheoryLessonRepository>(Lessons);
        services.AddSingleton<AutoElite.Application.Contracts.IContractRepository>(Contracts);
        services.AddSingleton<AutoElite.Application.Users.IUserRepository>(Users);
        services.AddSingleton<AutoElite.Application.Branches.IBranchRepository>(Branches);
        services.AddSingleton<IRepository<Branch>>(Branches);
        services.AddSingleton<IClassroomRepository>(Classrooms);
        services.AddSingleton<INonWorkingDayRepository>(Days);
        services.AddSingleton<ITopicMaterialRepository>(Materials);
        services.AddSingleton<ITopicCreditRepository>(Credits);
        services.AddSingleton<ITopicCheckRepository>(Checks);
        services.AddSingleton<AutoElite.Application.Documents.IDocumentRepository>(Documents);
        services.AddSingleton<IQuestionRepository>(Questions);
        services.AddSingleton<IQuestionPicker>(Picker);
        services.AddApplication();

        return services.BuildServiceProvider();
    }
}
