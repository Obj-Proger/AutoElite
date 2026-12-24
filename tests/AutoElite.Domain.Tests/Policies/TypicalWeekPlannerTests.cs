using static AutoElite.Domain.Tests.Entities.PracticeFixture;

namespace AutoElite.Domain.Tests.Policies;

public class TypicalWeekPlannerTests
{
    private static readonly TimeZoneInfo _moscow = TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow");
    private static readonly DateOnly _monday = new(2026, 3, 9);

    private static TypicalWeek Week(params WeeklyWindow[] windows) =>
        TypicalWeek.Create(InstructorId, 90, Car, LessonPlace.Unknown, windows, true).Value;

    private static TimeInterval Utc(int day, int hour, int minute = 0)
    {
        var start = new DateTime(2026, 3, day, hour, minute, 0, DateTimeKind.Utc);

        return TimeInterval.Create(start, start.AddMinutes(90)).Value;
    }

    private static TypicalWeekPlan Plan(TypicalWeek week, IReadOnlyList<TakenTime>? taken = null, Func<DateOnly, bool>? isDayOff = null, DateTime? now = null) =>
        TypicalWeekPlanner.Plan(week, _monday, _monday.AddDays(6), _moscow, now ?? Now, taken ?? [], isDayOff ?? (_ => false));

    [Fact]
    public void Plan_OpensWindowsAtLocalTime()
    {
        var plan = Plan(Week(WeeklyWindow.At(DayOfWeek.Wednesday, new(9, 0)), WeeklyWindow.At(DayOfWeek.Monday, new(11, 0)), WeeklyWindow.At(DayOfWeek.Monday, new(9, 0))));

        plan.ToOpen.Should().Equal(Utc(9, 6), Utc(9, 8), Utc(11, 6));
        plan.Skipped.Should().BeEmpty();
    }

    [Fact]
    public void Plan_SkipsBusyDaysOffAndWithdrawn()
    {
        var week = Week(WeeklyWindow.At(DayOfWeek.Monday, new(9, 0)), WeeklyWindow.At(DayOfWeek.Tuesday, new(9, 0)), WeeklyWindow.At(DayOfWeek.Wednesday, new(9, 0)), WeeklyWindow.At(DayOfWeek.Thursday, new(9, 0)));
        TakenTime[] taken = [new(Utc(9, 7), false, false), new(Utc(11, 6), true, true), new(Utc(12, 6), false, true)];

        var plan = Plan(week, taken, day => day.DayOfWeek == DayOfWeek.Tuesday);

        plan.ToOpen.Should().BeEmpty();
        plan.AlreadyOpen.Should().Be(1);
        plan.Skipped.Should().Equal(
            new SkippedWindow(Utc(9, 6), WindowSkipReason.Busy),
            new SkippedWindow(Utc(10, 6), WindowSkipReason.DayOff),
            new SkippedWindow(Utc(11, 6), WindowSkipReason.Withdrawn));
    }

    [Fact]
    public void Plan_LeavesOutPastWindows()
    {
        Plan(Week(WeeklyWindow.At(DayOfWeek.Monday, new(9, 0))), now: Utc(9, 6).StartUtc).ToOpen.Should().BeEmpty();
    }

    [Fact]
    public void Week_SortsWindowsFromMonday()
    {
        Week(WeeklyWindow.At(DayOfWeek.Sunday, new(9, 0)), WeeklyWindow.At(DayOfWeek.Monday, new(12, 0)), WeeklyWindow.At(DayOfWeek.Monday, new(9, 0))).Windows
            .Should().Equal(
                WeeklyWindow.At(DayOfWeek.Monday, new(9, 0)),
                WeeklyWindow.At(DayOfWeek.Monday, new(12, 0)),
                WeeklyWindow.At(DayOfWeek.Sunday, new(9, 0)));
    }

    [Fact]
    public void Week_NotValid_ReturnsMatchingError()
    {
        Result Create(int minutes, params WeeklyWindow[] windows) =>
            TypicalWeek.Create(InstructorId, minutes, Car, LessonPlace.Unknown, windows, true);

        Create(29).Error.Should().Be(DomainErrors.TypicalWeek.LessonMinutesOutOfRange);
        Create(241).Error.Should().Be(DomainErrors.TypicalWeek.LessonMinutesOutOfRange);
        Create(90, WeeklyWindow.At(DayOfWeek.Monday, new(9, 0)), WeeklyWindow.At(DayOfWeek.Monday, new(10, 0))).Error
            .Should().Be(DomainErrors.TypicalWeek.WindowsOverlap);
        Create(90, WeeklyWindow.At(DayOfWeek.Monday, new(23, 0))).Error.Should().Be(DomainErrors.TypicalWeek.WindowAfterMidnight);
        Create(90, WeeklyWindow.At(DayOfWeek.Monday, new(9, 0)), WeeklyWindow.At(DayOfWeek.Monday, new(10, 30))).IsSuccess.Should().BeTrue();
    }
}
