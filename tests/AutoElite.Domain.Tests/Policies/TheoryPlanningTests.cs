namespace AutoElite.Domain.Tests.Policies;

public class TheoryPlanningTests
{
    private static readonly Guid _signs = new("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid _marking = new("00000000-0000-0000-0000-00000000000b");
    private static readonly Guid _lights = new("00000000-0000-0000-0000-00000000000c");

    private static readonly PlannedTopic[] _topics = [new(_signs, 3), new(_marking, 1), new(_lights, 2)];

    [Theory]
    [InlineData(1, 45)]
    [InlineData(2, 100)]
    [InlineData(4, 210)]
    public void TheoryRules_LengthOf_AddsTheBreaks(int hours, int minutes)
    {
        TheoryRules.Default.LengthOf(hours).Should().Be(TimeSpan.FromMinutes(minutes));
        TheoryRules.Default.HoursIn(TimeSpan.FromMinutes(minutes)).Should().Be(hours);
    }

    [Fact]
    public void TheoryRules_HoursIn_TakesTheClosest_WithinBounds()
    {
        TheoryRules.Default.HoursIn(TimeSpan.FromMinutes(90)).Should().Be(2);
        TheoryRules.Default.HoursIn(TimeSpan.FromMinutes(10)).Should().Be(1);
        TheoryRules.Default.HoursIn(TimeSpan.FromHours(12)).Should().Be(TheoryRules.MaxLessonHours);
    }

    [Fact]
    public void TheoryRules_IsValid_ChecksTheBounds()
    {
        TheoryRules.Default.IsValid().Should().BeTrue();
        (TheoryRules.Default with { AcademicHourMinutes = 29 }).IsValid().Should().BeFalse();
        (TheoryRules.Default with { SelfStudyPassPercent = 101 }).IsValid().Should().BeFalse();
        (TheoryRules.Default with { JoinLeadMinutes = 61 }).IsValid().Should().BeFalse();
        (TheoryRules.Default with { SelfStudyCredit = false, GroupMakeUp = false, IndividualMakeUp = false }).AnyMakeUp.Should().BeFalse();
    }

    [Fact]
    public void TopicLayout_PartsOf_MergesFollowingHours()
    {
        var hours = TopicLayout.HoursOf(_topics);

        hours.Should().HaveCount(6);
        TopicLayout.PartsOf(hours.Skip(2).Take(3)).Select(part => (part.TopicId, part.FirstHour, part.LastHour))
            .Should().Equal((_signs, 3, 3), (_marking, 1, 1), (_lights, 1, 1));
        TopicLayout.HoursOf(TopicLayout.PartsOf(hours)).Should().Equal(hours);
    }

    [Fact]
    public void TopicLayout_ZeroHourTopic_TakesOneHour()
    {
        TopicLayout.HoursOf([new PlannedTopic(_signs, 0)]).Should().Equal(new TopicHour(_signs, 1));
    }

    [Fact]
    public void TopicLayout_Lay_FillsLessonsInOrder_AndLeavesTheRest()
    {
        var (lessons, left) = TopicLayout.Lay(TopicLayout.HoursOf(_topics), [2, 2]);

        lessons.Select(lesson => lesson.Count).Should().Equal(2, 2);
        lessons[1].Should().Equal(new TopicHour(_signs, 3), new TopicHour(_marking, 1));
        left.Should().Equal(new TopicHour(_lights, 1), new TopicHour(_lights, 2));
    }

    [Fact]
    public void TopicLayout_Remaining_StartsFromATopic_WithoutCoveredHours()
    {
        var covered = new HashSet<TopicHour> { new(_lights, 1) };

        TopicLayout.Remaining(_topics, _marking, covered).Should().Equal(new TopicHour(_marking, 1), new TopicHour(_lights, 2));
        TopicLayout.Remaining(_topics, null, covered).Should().HaveCount(5);
    }

    [Fact]
    public void SchedulePlanner_LaysLessonsOnTemplateDays_SkippingDaysOff()
    {
        var template = GroupScheduleTemplate.Create([DayOfWeek.Monday, DayOfWeek.Wednesday], new TimeOnly(9, 0), 2, LessonFormat.InPerson, null).Value;
        var monday = new DateOnly(2026, 12, 7);

        var plan = SchedulePlanner.Plan(template, monday, TopicLayout.HoursOf(_topics), day => day == monday.AddDays(2));

        plan.Lessons.Select(lesson => lesson.Date).Should().Equal(monday, monday.AddDays(7), monday.AddDays(9));
        plan.Lessons.Select(lesson => lesson.Hours).Should().Equal(2, 2, 2);
        plan.SkippedDays.Should().Equal(monday.AddDays(2));
        plan.Lessons[1].Parts.Should().HaveCount(2);
    }

    [Fact]
    public void SchedulePlanner_LastLesson_TakesWhatIsLeft_NextDaySkipsDaysOff()
    {
        var template = GroupScheduleTemplate.Create([DayOfWeek.Tuesday], new TimeOnly(18, 0), 4, LessonFormat.Online, null).Value;
        var plan = SchedulePlanner.Plan(template, new DateOnly(2026, 12, 7), TopicLayout.HoursOf(_topics), _ => false);

        plan.Lessons.Select(lesson => lesson.Hours).Should().Equal(4, 2);
        SchedulePlanner.NextDay(template, new DateOnly(2026, 12, 8), day => day == new DateOnly(2026, 12, 15))
            .Should().Be(new DateOnly(2026, 12, 22));
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", "https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ?t=10", "https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ")]
    [InlineData("https://youtube.com/shorts/dQw4w9WgXcQ", "https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ")]
    [InlineData("https://rutube.ru/video/0123456789abcdef0123456789abcdef/", "https://rutube.ru/play/embed/0123456789abcdef0123456789abcdef")]
    [InlineData("https://vk.com/video-12345_456239017", "https://vk.com/video_ext.php?oid=-12345&id=456239017")]
    [InlineData("https://vkvideo.ru/video-12345_456239017", "https://vk.com/video_ext.php?oid=-12345&id=456239017")]
    [InlineData("https://example.com/video.mp4", null)]
    [InlineData("not a link", null)]
    public void VideoLinks_EmbedKnownHosts(string url, string? embed)
    {
        VideoLinks.EmbedUrl(url).Should().Be(embed);
    }
}
