using static AutoElite.Domain.Tests.Entities.PracticeFixture;

namespace AutoElite.Domain.Tests.Policies;

public class DrivingBookingPolicyTests
{
    private static readonly DateOnly _today = new(2026, 3, 2); // Monday
    private static readonly DateOnly _day = new(2026, 3, 5);
    private static readonly PracticeRules _rules = PracticeRules.Default;

    private static StudentBookingState State(params CountedLesson[] lessons) =>
        new(_today, lessons, new PracticeHours(56, 20, 1.5m, 1.5m), 1m, false, InstructorId, false);

    private static Result Check(StudentBookingState state, PracticeRules? rules = null, Guid? instructorId = null, decimal hours = 1.5m, DateOnly? day = null) =>
        DrivingBookingPolicy.Check(rules ?? _rules, state, instructorId ?? InstructorId, day ?? _day, hours);

    [Fact]
    public void Check_WithinRules_Succeeds()
    {
        Check(State(new CountedLesson(_day, 1.5m, true))).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Check_LimitOfLessonsAhead_Fails()
    {
        Check(State(new(_today.AddDays(1), 1.5m, true), new(_today.AddDays(8), 1.5m, true))).Error
            .Should().Be(DomainErrors.DrivingSlot.TooManyActiveBookings);
    }

    [Fact]
    public void Check_HoursOfDay_Fails()
    {
        Check(State(new CountedLesson(_day, 2m, true))).Error.Should().Be(DomainErrors.DrivingSlot.DayLimitReached);
    }

    [Fact]
    public void Check_HoursOfWeek_CountsFromMondayIncludingDriven()
    {
        var state = State(new(_today, 3m, false), new(_today.AddDays(1), 2m, false), new(_today.AddDays(-1), 3m, false));

        Check(state).Error.Should().Be(DomainErrors.DrivingSlot.WeekLimitReached);
        Check(state, hours: 1m).IsSuccess.Should().BeTrue();
        Check(state, day: _today.AddDays(7)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Check_BeyondHorizon_Fails()
    {
        Check(State(), day: _today.AddDays(14)).IsSuccess.Should().BeTrue();
        Check(State(), day: _today.AddDays(15)).Error.Should().Be(DomainErrors.DrivingSlot.BookingNotOpenYet);
    }

    [Fact]
    public void Check_HoursOfContract_Fails()
    {
        var state = State() with { Hours = new PracticeHours(56, 53, 1m, 1m) };

        Check(state, hours: 1m).IsSuccess.Should().BeTrue();
        Check(state).Error.Should().Be(DomainErrors.DrivingSlot.NoHoursLeft);
    }

    [Fact]
    public void Check_OnlyPaidHours_LimitsByPaidShare()
    {
        var rules = _rules with { OnlyPaidHours = true };

        Check(State() with { PaidShare = 0.4m }, rules).Error.Should().Be(DomainErrors.DrivingSlot.HoursNotPaid);
        Check(State() with { PaidShare = 0.5m }, rules).IsSuccess.Should().BeTrue();
        Check(State() with { PaidShare = 0m }).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Check_OverdueDebt_FailsOnlyWhenSchoolSaysSo()
    {
        var state = State() with { HasOverdueDebt = true };

        Check(state).IsSuccess.Should().BeTrue();
        Check(state, _rules with { BlockOnOverdueDebt = true }).Error.Should().Be(DomainErrors.DrivingSlot.OverdueDebt);
    }

    [Fact]
    public void Check_OwnUnlessFull_AllowsOthersWithoutOwnWindows()
    {
        var rules = _rules with { InstructorChoice = InstructorChoice.OwnUnlessFull };

        Check(State(), rules, OtherInstructorId).Error.Should().Be(DomainErrors.DrivingSlot.OwnInstructorHasWindows);
        Check(State() with { OwnInstructorIsFull = true }, rules, OtherInstructorId).IsSuccess.Should().BeTrue();
        Check(State() with { OwnInstructorId = null }, rules, OtherInstructorId).IsSuccess.Should().BeTrue();
        Check(State(), rules).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Check_OwnOnly_KeepsToOwnInstructor()
    {
        var rules = _rules with { InstructorChoice = InstructorChoice.OwnOnly };

        Check(State(), rules, OtherInstructorId).Error.Should().Be(DomainErrors.DrivingSlot.OwnInstructorOnly);
        Check(State() with { OwnInstructorId = null }, rules).Error.Should().Be(DomainErrors.DrivingSlot.OwnInstructorNotChosen);
        Check(State(), rules).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void PracticeHours_CountsBoughtHoursAndBurned()
    {
        var contract = Contract();
        contract.AddService(AdditionalService.Create("Extra hour", null, ServiceUnit.Hour, Money.Create(2000m, Rub).Value).Value, 3, Now);
        contract.RecordPracticeLesson(2m, null, 10);
        contract.BurnPracticeHours(1.5m);

        var hours = PracticeHours.Of(contract, 56, 1.5m);

        hours.Should().Be(new PracticeHours(59, 2, 1.5m, 1.5m));
        hours.Left.Should().Be(54m);
    }

    [Fact]
    public void Settings_UpdatePracticeRules_KeepsServiceOnlyWhenCharged()
    {
        var settings = SchoolSettings.CreateDefault(Rub);
        settings.PracticeRules.Should().Be(PracticeRules.Default);
        var serviceId = Guid.NewGuid();

        settings.UpdatePracticeRules(_rules with { MissedLesson = MissedLessonConsequence.ChargeService }).Error
            .Should().Be(DomainErrors.SchoolSettings.MissedLessonServiceRequired);
        settings.UpdatePracticeRules(_rules with { MissedLesson = MissedLessonConsequence.ChargeService, MissedLessonServiceId = serviceId })
            .IsSuccess.Should().BeTrue();
        settings.MissedLessonServiceId.Should().Be(serviceId);
        settings.UpdatePracticeRules(_rules with { MissedLessonServiceId = serviceId });
        settings.MissedLessonServiceId.Should().BeNull();
    }

    [Theory]
    [InlineData(0, 3, 6, 14, 30, 3)]
    [InlineData(2, 7, 6, 14, 30, 3)]
    [InlineData(2, 3, 61, 14, 30, 3)]
    [InlineData(2, 3, 6, 91, 30, 3)]
    [InlineData(2, 3, 6, 14, 4, 3)]
    [InlineData(2, 3, 6, 14, 30, 49)]
    public void Settings_UpdatePracticeRules_OutOfRange_Fails(int active, int day, int week, int horizon, int hold, int openToAll)
    {
        SchoolSettings.CreateDefault(Rub).UpdatePracticeRules(_rules with
        {
            MaxActiveBookings = active,
            MaxHoursPerDay = day,
            MaxHoursPerWeek = week,
            BookingHorizonDays = horizon,
            HoldMinutes = hold,
            OpenToAllHours = openToAll
        }).Error.Should().Be(DomainErrors.SchoolSettings.PracticeRulesOutOfRange);
    }
}
