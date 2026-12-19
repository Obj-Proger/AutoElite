namespace AutoElite.Domain.Tests.Policies;

public class TheoryProgressPolicyTests
{
    private static readonly Guid _signs = Guid.NewGuid();
    private static readonly Guid _marking = Guid.NewGuid();
    private static readonly Guid _lights = Guid.NewGuid();
    private static readonly DateTime _now = new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

    private static readonly PlannedTopic[] _topics = [new(_signs, 4), new(_marking, 2), new(_lights, 2)];

    private static readonly Dictionary<Guid, TopicCreditKind> _noCredits = [];

    [Fact]
    public void AttendedAndMissedHours_GiveStatesAndDebt()
    {
        var lessons = new[]
        {
            Lesson(-10, present: true, (_signs, 1, 2)),
            Lesson(-8, present: false, (_signs, 3, 4)),
            Lesson(-6, present: true, (_marking, 1, 2)),
            Lesson(3, present: null, (_lights, 1, 2)),
        };

        var progress = TheoryProgressPolicy.Evaluate(_topics, lessons, _noCredits, _now);

        progress.Topics.Select(topic => topic.State).Should().Equal(TopicState.Missed, TopicState.Attended, TopicState.Ahead);
        progress.Topics[0].MissedHours.Should().Be(2);
        progress.Topics[2].ScheduledHours.Should().Be(2);
        progress.Topics[2].NextLessonUtc.Should().Be(_now.AddDays(3));
        progress.PlannedHours.Should().Be(8);
        progress.CountedHours.Should().Be(4);
        progress.MissedHours.Should().Be(2);
        progress.Debt.Select(topic => topic.TopicId).Should().Equal(_signs);
    }

    [Fact]
    public void CreditedTopic_CountsInFull_AndLeavesTheDebt()
    {
        var lessons = new[] { Lesson(-8, present: false, (_signs, 1, 4)) };
        var credits = new Dictionary<Guid, TopicCreditKind> { [_signs] = TopicCreditKind.Individual };

        var progress = TheoryProgressPolicy.Evaluate(_topics, lessons, credits, _now);

        progress.Topics[0].State.Should().Be(TopicState.Credited);
        progress.Topics[0].MissedHours.Should().Be(0);
        progress.CountedHours.Should().Be(4);
        progress.Debt.Should().BeEmpty();
    }

    [Fact]
    public void LessonInProgress_And_CancelledLesson()
    {
        var lessons = new[]
        {
            Lesson(-1, present: true, (_signs, 1, 2)),
            Lesson(-2, present: null, cancelled: true, parts: (_marking, 1, 2)),
        };

        var progress = TheoryProgressPolicy.Evaluate(_topics, lessons, _noCredits, _now);

        progress.Topics[0].State.Should().Be(TopicState.InProgress);
        progress.Topics[1].State.Should().Be(TopicState.Ahead);
    }

    [Fact]
    public void Transfer_TopicsTheNewGroupWentThroughBefore_BecomeDebt_OldGroupAfterLeavingDoesNot()
    {
        var lessons = new[]
        {
            // The new group went through the signs before the student came.
            Lesson(-20, present: null, wasMember: false, current: true, parts: (_signs, 1, 4)),
            // The old group went through the marking after the student left.
            Lesson(-5, present: null, wasMember: false, current: false, parts: (_marking, 1, 2)),
            // The student came as a guest to the old group's lesson on the lights.
            Lesson(-3, present: true, wasMember: false, current: false, parts: (_lights, 1, 2)),
        };

        var progress = TheoryProgressPolicy.Evaluate(_topics, lessons, _noCredits, _now);

        progress.Topics.Select(topic => topic.State).Should().Equal(TopicState.Missed, TopicState.Ahead, TopicState.Attended);
        progress.CountedHours.Should().Be(2);
    }

    [Fact]
    public void HoursBeyondThePlan_AreNotCounted()
    {
        var lessons = new[] { Lesson(-2, present: true, (_lights, 1, 3)) };

        var progress = TheoryProgressPolicy.Evaluate(_topics, lessons, _noCredits, _now);

        progress.Topics[2].AttendedHours.Should().Be(2);
        progress.CountedHours.Should().Be(2);
    }

    [Theory]
    [InlineData(MaterialVisibility.All, null, false, false, TopicState.Ahead, true)]
    [InlineData(MaterialVisibility.AfterLesson, GroupFormat.InPerson, false, false, TopicState.Ahead, false)]
    [InlineData(MaterialVisibility.AfterLesson, GroupFormat.InPerson, true, false, TopicState.InProgress, true)]
    [InlineData(MaterialVisibility.ByInstructor, GroupFormat.InPerson, true, false, TopicState.Attended, false)]
    [InlineData(MaterialVisibility.ByInstructor, GroupFormat.Online, true, true, TopicState.Attended, true)]
    [InlineData(MaterialVisibility.ByInstructor, GroupFormat.SelfStudy, false, false, TopicState.Ahead, true)]
    [InlineData(MaterialVisibility.ByInstructor, GroupFormat.InPerson, false, false, TopicState.Missed, true)]
    public void MaterialAccess_FollowsTheSchoolRule(
        MaterialVisibility visibility, GroupFormat? format, bool started, bool opened, TopicState state, bool open)
    {
        MaterialAccess.IsOpen(visibility, format, started, opened, state).Should().Be(open);
    }

    private static StudentLesson Lesson(int days, bool? present, params (Guid Topic, int First, int Last)[] parts) =>
        Lesson(days, present, cancelled: false, wasMember: true, current: true, parts);

    private static StudentLesson Lesson(
        int days, bool? present, bool cancelled = false, bool wasMember = true, bool current = true, params (Guid Topic, int First, int Last)[] parts) =>
        new(_now.AddDays(days), cancelled, [.. parts.Select(part => LessonTopicPart.Create(part.Topic, part.First, part.Last).Value)], wasMember, current, present);
}
