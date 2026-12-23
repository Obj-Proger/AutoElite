using AutoElite.Application.Courses.PlanCourseTheory;
using AutoElite.Application.Theory;
using AutoElite.Domain.Enums;

namespace AutoElite.API.DemoData;

/// <summary>
/// The theory of the demo school: the academic hours of the topics of the course, the materials of the first topics,
/// a classroom in each branch and the public holidays the school does not teach on.
/// </summary>
internal sealed partial class DemoDataSeeder
{
    // Two academic hours of 45 minutes with a break of 10, the school's default rules.
    private const int LessonHours = 2;

    // The lesson of B-1 the second student missed, ill: the road signs, which B-2 goes through after the demo is made.
    private const int SignsLessonMissed = 5;

    private const string CentralVideoLink = "https://meet.example.com/autoelite-b1";

    private const string RulesLink = "https://www.consultant.ru/document/cons_doc_LAW_2709/";

    private static readonly TimeSpan LessonLength = TimeSpan.FromMinutes(45 + 10 + 45);

    // The academic hours of the topics of the course, in their order: 134 in all, as the course plans.
    private static readonly int[] _topicHours = [8, 24, 8, 12, 20, 16, 30, 16];

    // The public holidays of the year: the first day, the last, and the name.
    private static readonly (int Month, int Day, int LastDay, string Name)[] _holidays =
    [
        (1, 1, 8, "Новогодние каникулы"),
        (2, 23, 23, "День защитника Отечества"),
        (3, 8, 8, "Международный женский день"),
        (5, 1, 1, "Праздник Весны и Труда"),
        (5, 9, 9, "День Победы"),
        (6, 12, 12, "День России"),
        (11, 4, 4, "День народного единства")
    ];

    // The hours of the topics, the materials, the classrooms and the holidays after the lessons the demo plans.
    private async Task SetUpTheoryAsync(DemoSchool school, DemoCaller administrator, CancellationToken cancellationToken)
    {
        for (var index = 0; index < school.TopicIds.Count; index++)
        {
            await SendAsync(
                administrator,
                new PlanCourseTopicCommand(school.CourseB, school.TopicIds[index], _topicHours[index % _topicHours.Length], null),
                cancellationToken);
        }

        await AddMaterialAsync(0, new TopicMaterialInput(
            MaterialKind.Article,
            "Основные понятия",
            null,
            "Водитель — лицо, управляющее транспортным средством. Пешеход — лицо, находящееся вне транспортного средства "
            + "на дороге либо на пешеходной или велопешеходной дорожке и не производящее на них работу.\n\n"
            + "Дорога включает в себя одну или несколько проезжих частей, а также трамвайные пути, тротуары, обочины и "
            + "разделительные полосы при их наличии.",
            null,
            5));
        await AddMaterialAsync(0, new TopicMaterialInput(MaterialKind.Link, "Правила дорожного движения", RulesLink, null, null, null));
        await AddMaterialAsync(1, new TopicMaterialInput(
            MaterialKind.Article,
            "Группы дорожных знаков",
            null,
            "Знаки делятся на восемь групп: предупреждающие, знаки приоритета, запрещающие, предписывающие, особых "
            + "предписаний, информационные, знаки сервиса и знаки дополнительной информации.\n\n"
            + "Временные знаки на жёлтом фоне отменяют постоянные, если их значения противоречат друг другу.",
            null,
            7));
        await AddMaterialAsync(1, new TopicMaterialInput(
            MaterialKind.Link, "Приложение 1 к ПДД. Дорожные знаки", RulesLink, null, null, null));

        school.CentralClassroomId = await SendAsync(
            administrator, new CreateClassroomCommand(school.CentralId, "Аудитория 1", 24), cancellationToken);
        school.NorthClassroomId = await SendAsync(
            administrator, new CreateClassroomCommand(school.NorthId, "Аудитория 2", 14), cancellationToken);

        // Only the holidays after the lessons of the demo, which are planned without them.
        var after = school.Today.AddDays(DaysAhead);
        foreach (var (month, day, lastDay, name) in _holidays)
        {
            var start = new DateOnly(after.Year, month, day);
            if (start <= after)
                start = start.AddYears(1);

            var end = new DateOnly(start.Year, month, lastDay);
            await SendAsync(
                administrator, new CreateNonWorkingDayCommand(start, end == start ? null : end, name), cancellationToken);
        }

        Task<Guid> AddMaterialAsync(int topic, TopicMaterialInput material) =>
            SendAsync(administrator, new AddTopicMaterialCommand(school.CourseB, school.TopicIds[topic], material), cancellationToken);
    }

    // The topic and its first hour a lesson of a group covers, the groups going through the programme in order.
    private static (Guid TopicId, int FirstHour) PartOf(DemoSchool school, int lesson)
    {
        var hour = (lesson * LessonHours) % _topicHours.Sum();
        for (var index = 0; ; index++)
        {
            var hours = _topicHours[index % _topicHours.Length];
            if (hour < hours)
                return (school.TopicIds[index], hour + 1);

            hour -= hours;
        }
    }
}
