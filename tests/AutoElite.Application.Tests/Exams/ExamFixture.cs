using AutoElite.Application.Theory;
using AutoElite.Application.Exams;
using AutoElite.Application.Settings;
using AutoElite.Application.StudentPaths;
using AutoElite.Application.TestSessions;
using AutoElite.Application.Users;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Application.Tests.Exams;

/// <summary>
/// A group with its responsible instructor, a member with a contract, a small theory template and a question bank
/// for the exam tests.
/// </summary>
internal sealed class ExamFixture
{
    public static readonly DateTime ExamTime = TestData.Now.AddDays(7);

    public ExamFixture()
    {
        Instructor = SeedStaff("theory@example.com", UserRole.TheoryInstructor);
        Group = StudyGroup.Create(
                "B-2026-03", Course, Instructor.UserId!.Value, null, new DateOnly(2026, 2, 1), new DateOnly(2026, 6, 30), 20)
            .Value;
        Groups.Seed(Group);

        // Two questions from all topics, no mistakes allowed.
        var rules = TestRules.Create(2, TimeSpan.FromMinutes(10), 0, null, 0, TimeSpan.Zero).Value;
        Template = TestTemplate.Create("Exam B", LicenseCategory.B, rules, [TestBlock.Create(2, []).Value], null).Value;
        Templates.Seed(Template);

        var topicId = Course.AddTopic("Road signs", null).Value.Id;
        for (var index = 0; index < 3; index++)
        {
            Picker.Bank.Add(Question.Create(
                    $"Question {index}", null, topicId, [LicenseCategory.B], QuestionSource.School, null,
                    [new AnswerOptionDraft("Right", true), new AnswerOptionDraft("Wrong", false)])
                .Value);
        }

        Member = SeedContract("member@example.com");
        Group.Enroll(Member, TestData.Now);
        Student = new FakeCurrentUser { UserId = Member.StudentId, Roles = new HashSet<UserRole> { UserRole.Student } };

        // Every student is admitted unless a test asks for a condition.
        var settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value);
        settings.UpdateExams(
            FakeStudentPathReader.NothingRequired, NotAdmittedPolicy.Block, 1, null, 30, ContractCompletionMode.OnCertificate,
            true, StateExamRules.Default);
        Settings.Settings = settings;
    }

    public InMemoryRepository<Exam> Exams { get; } = new();

    public FakeStudyGroupRepository Groups { get; } = new();

    public FakeCourseRepository CourseRepository { get; } = new();

    public FakeTheoryLessonRepository Lessons { get; } = new();

    public InMemoryRepository<TestTemplate> Templates { get; } = new();

    public FakeContractRepository Contracts { get; } = new();

    public FakeTestSessionRepository Sessions { get; } = new();

    public FakeQuestionPicker Picker { get; } = new();

    public FakeSchoolSettingsRepository Settings { get; } = new();

    public FakeStudentPathReader PathReader { get; } = new();

    public FakeAdditionalServiceRepository Services { get; } = new();

    public InMemoryRepository<Branch> Branches { get; } = new();

    public Course Course { get; } = TestData.NewCourse();

    public FakeUserRepository Users { get; } = new();

    public FakeUserRoleRepository Roles { get; } = new();

    public FakeCurrentUser Instructor { get; }

    public Examiners Examiners => new(new StaffMembers(Users, Roles));

    /// <summary>Adds an active member of the staff with a role and signs them in.</summary>
    public FakeCurrentUser SeedStaff(string email, UserRole role)
    {
        var user = TestData.NewUser(email);
        Users.Seed(user);
        Roles.Seed(user.Id, role);

        return new FakeCurrentUser { UserId = user.Id, Roles = new HashSet<UserRole> { role } };
    }

    public StudyGroup Group { get; }

    public TestTemplate Template { get; }

    public Contract Member { get; }

    public FakeCurrentUser Student { get; }

    public ExamAccess CreateAccess(FakeCurrentUser caller) => new(Exams, Groups, caller);

    public TestAttempts CreateAttempts(TimeProvider clock) => new(Sessions, new SessionQuestions(Picker), clock);

    public StudentPaths.StudentPaths CreatePaths(TimeProvider clock) =>
        new(
            PathReader,
            CourseRepository,
            new TheoryBooks(Groups, Lessons, new FakeTopicCreditRepository(), new SchoolSettingsProvider(Settings), clock),
            new SchoolSettingsProvider(Settings),
            new LocalTimes(Branches, Settings),
            clock);

    public ExamRetakes CreateRetakes() => new(PathReader, new SchoolSettingsProvider(Settings), Services);

    /// <summary>Makes the admission require the theory, which the default records of the reader do not meet.</summary>
    public void RequireTheoryNotAttended(NotAdmittedPolicy policy = NotAdmittedPolicy.Block)
    {
        var admission = FakeStudentPathReader.NothingRequired with { RequireTheory = true };
        Settings.Settings!.UpdateExams(admission, policy, 1, null, 30, ContractCompletionMode.OnCertificate, true, StateExamRules.Default);
        PathReader.Records = PathReader.Records with { TheoryLessonsAttended = 2 };
    }

    /// <summary>Charges a paid retake with a service on sale after the given number of free ones.</summary>
    public AdditionalService ChargeRetakes(int freeRetakes)
    {
        var service = AdditionalService.Create(
                "Exam retake", null, ServiceUnit.Attempt, Money.Create(1500m, Currency.Create("RUB").Value).Value)
            .Value;
        Services.Seed(service);
        var current = Settings.Settings!;
        current.UpdateExams(
            current.AdmissionRules, current.NotAdmittedPolicy, freeRetakes, service.Id, 30, ContractCompletionMode.OnCertificate,
            true, StateExamRules.Default);

        return service;
    }

    public Contract SeedContract(string email)
    {
        var contract = Contract.Create(
                $"AE-{Contracts.Items.Count + 1}", TestData.NewUser(email), Course, Course.Price, Transmission.Manual, null,
                new DateOnly(2026, 2, 1), new DateOnly(2026, 6, 30), TestData.Now)
            .Value;
        Contracts.Seed(contract);

        return contract;
    }

    public Exam SeedExam(ExamKind kind = ExamKind.Theory)
    {
        var exam = Exam.Schedule(Group, kind, kind == ExamKind.Theory ? Template : null, ExamTime, TestData.Now).Value;
        Exams.Seed(exam);

        return exam;
    }
}
