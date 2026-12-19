namespace AutoElite.Domain.Tests.Entities;

/// <summary>A course with topics planned in academic hours, a group and a student, for the tests of bundle 37.</summary>
internal sealed class TheoryProgrammeFixture
{
    public static readonly DateTime Now = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

    public static readonly Guid InstructorId = new("33333333-3333-3333-3333-333333333333");

    private static readonly Currency _rub = Currency.Create("RUB").Value;

    public TheoryProgrammeFixture()
    {
        Course = Course.Create("Category B", LicenseCategory.B, Money.Create(62000m, _rub).Value, 10, 56, null).Value;
        Signs = AddTopic("Road signs", 6);
        Marking = AddTopic("Road marking", 2);
        Lights = AddTopic("Traffic lights", 2);
        Group = StudyGroup.Create("B-1", Course, InstructorId, null, new DateOnly(2026, 12, 1), new DateOnly(2027, 3, 1), 20).Value;
        OtherGroup = StudyGroup.Create("B-2", Course, InstructorId, null, new DateOnly(2026, 12, 1), new DateOnly(2027, 3, 1), 20).Value;
        Contract = NewContract("ivan@example.com");
    }

    public Course Course { get; }

    public CourseTopic Signs { get; }

    public CourseTopic Marking { get; }

    public CourseTopic Lights { get; }

    public StudyGroup Group { get; }

    public StudyGroup OtherGroup { get; }

    public Contract Contract { get; }

    public Contract NewContract(string email)
    {
        var student = User.Create(FullName.Create("Ivanov", "Ivan").Value, Email.Create(email).Value, null, null, Now).Value;

        return Contract.Create(
            "AE-" + email, student, Course, Money.Create(62000m, _rub).Value, Transmission.Manual, null,
            new DateOnly(2026, 12, 1), new DateOnly(2027, 4, 1), Now).Value;
    }

    public static LessonTopicPart Part(CourseTopic topic, int first, int last) => LessonTopicPart.Create(topic.Id, first, last).Value;

    public static TimeInterval At(DateTime start, int minutes = 100) => TimeInterval.Create(start, start.AddMinutes(minutes)).Value;

    public TheoryLesson Lesson(StudyGroup group, DateTime start, params LessonTopicPart[] parts) =>
        TheoryLesson.Schedule(group, Course, parts, InstructorId, At(start), LessonSetting.InPerson, Now).Value;

    private CourseTopic AddTopic(string title, int hours)
    {
        var topic = Course.AddTopic(title, null).Value;
        Course.PlanTopic(topic.Id, hours, []);

        return topic;
    }
}
