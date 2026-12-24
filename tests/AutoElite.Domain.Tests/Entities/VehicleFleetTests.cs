namespace AutoElite.Domain.Tests.Entities;

public class VehicleFleetTests
{
    private static readonly DateTime _now = new(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly _today = new(2026, 3, 10);
    private static readonly Guid _oil = Guid.CreateVersion7();
    private static readonly FleetRules _rules = FleetRules.Default;

    private readonly Vehicle _vehicle = Vehicle.Register(
            LicensePlate.Create("A123BC66").Value, "Lada", "Vesta", 2024, LicenseCategory.B, Transmission.Manual, null, _now)
        .Value;

    private static VehiclePaper Paper(DateOnly? until) =>
        VehiclePaper.Add(Guid.CreateVersion7(), Guid.CreateVersion7(), new PaperContent(null, null, until, null)).Value;

    [Fact]
    public void RecordOdometer_BelowTheKnown_IsRefused()
    {
        _vehicle.RecordOdometer(50_000, _now);

        _vehicle.RecordOdometer(49_999, _now.AddDays(1)).Error.Should().Be(DomainErrors.Vehicle.OdometerGoesDown);
        _vehicle.OdometerKm.Should().Be(50_000);
    }

    [Fact]
    public void RecordOdometer_ReadBeforeTheKnown_IsLeftOut()
    {
        _vehicle.RecordOdometer(50_000, _now);

        _vehicle.RecordOdometer(49_000, _now.AddDays(-1)).IsSuccess.Should().BeTrue();
        _vehicle.OdometerKm.Should().Be(50_000);
        _vehicle.OdometerAtUtc.Should().Be(_now);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(Vehicle.MaxOdometerKm + 1)]
    public void CorrectOdometer_OutOfRange_IsRefused(int odometerKm) =>
        _vehicle.CorrectOdometer(odometerKm, _now).Error.Should().Be(DomainErrors.Vehicle.OdometerOutOfRange);

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]
    [InlineData(12, true)]
    [InlineData(13, false)]
    public void IsInRepairOn_CountsTheDaysBeforeItReturns(int day, bool expected)
    {
        _vehicle.SendToRepair(new DateOnly(2026, 3, 10), new DateOnly(2026, 3, 13), "Clutch").IsSuccess.Should().BeTrue();

        _vehicle.IsInRepairOn(new DateOnly(2026, 3, day), _today).Should().Be(expected);
    }

    [Fact]
    public void IsInRepairOn_RepairThatWasNotFinishedInTime_GoesOnToday()
    {
        _vehicle.SendToRepair(_today.AddDays(-5), _today.AddDays(-2), null);

        _vehicle.IsInRepairOn(_today, _today).Should().BeTrue();
        _vehicle.IsInRepairOn(_today.AddDays(1), _today).Should().BeFalse();
    }

    [Fact]
    public void SendToRepair_ReturnsOnTheFirstDay_IsRefused() =>
        _vehicle.SendToRepair(_today, _today, null).Error.Should().Be(DomainErrors.Vehicle.RepairEndsBeforeStart);

    [Fact]
    public void ReturnFromRepair_VehicleThatWorks_IsRefused() =>
        _vehicle.ReturnFromRepair().Error.Should().Be(DomainErrors.Vehicle.NotInRepair);

    [Theory]
    [InlineData(38_999, DueState.Fine)]
    [InlineData(39_000, DueState.Soon)]
    [InlineData(40_000, DueState.Soon)]
    [InlineData(40_001, DueState.Overdue)]
    public void Maintenance_ByDistance_IsDueNearTheNextMileage(int odometerKm, DueState expected)
    {
        _vehicle.PlanMaintenance(_oil, new MaintenanceInterval(10_000, null), _today, 30_000, _today);
        _vehicle.RecordOdometer(odometerKm, _now);

        _vehicle.MaintenanceStateOn(_today, _rules).Should().Be(expected);
    }

    [Theory]
    [InlineData(15, DueState.Fine)]
    [InlineData(14, DueState.Soon)]
    [InlineData(0, DueState.Soon)]
    [InlineData(-1, DueState.Overdue)]
    public void Maintenance_ByTime_IsDueNearTheNextDay(int daysLeft, DueState expected)
    {
        var next = _today.AddDays(daysLeft);
        var last = next.AddMonths(-6);
        _vehicle.PlanMaintenance(_oil, new MaintenanceInterval(null, 6), last, 30_000, _today);
        var exact = _vehicle.MaintenanceRules.Single().NextOn!.Value.DayNumber - next.DayNumber;

        _vehicle.MaintenanceStateOn(_today.AddDays(exact), _rules).Should().Be(expected);
    }

    [Fact]
    public void Maintenance_TheEarlierOfDistanceAndTime_Decides()
    {
        _vehicle.PlanMaintenance(_oil, new MaintenanceInterval(10_000, 12), _today.AddYears(-2), 30_000, _today);
        _vehicle.RecordOdometer(31_000, _now);

        _vehicle.MaintenanceStateOn(_today, _rules).Should().Be(DueState.Overdue);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(100, null)]
    [InlineData(null, 0)]
    public void PlanMaintenance_WithoutASensibleInterval_IsRefused(int? everyKm, int? everyMonths) =>
        _vehicle.PlanMaintenance(_oil, new MaintenanceInterval(everyKm, everyMonths), _today, 0, _today)
            .Error.Should().Be(DomainErrors.Vehicle.MaintenanceIntervalOutOfRange);

    [Fact]
    public void PlanMaintenance_SameWorkAgain_ChangesItsPlan()
    {
        _vehicle.PlanMaintenance(_oil, new MaintenanceInterval(10_000, null), _today, 0, _today);
        _vehicle.PlanMaintenance(_oil, new MaintenanceInterval(8_000, null), _today, 0, _today);

        _vehicle.MaintenanceRules.Should().ContainSingle().Which.EveryKm.Should().Be(8_000);
    }

    [Fact]
    public void Apply_EntryOfAnEarlierService_LeavesThePlan()
    {
        _vehicle.PlanMaintenance(_oil, new MaintenanceInterval(10_000, null), _today, 30_000, _today);
        var earlier = VehicleEvent.Record(
            _vehicle.Id,
            new VehicleEventContent(VehicleEventKind.Maintenance, _oil, _today.AddDays(-100), 20_000, null, null),
            Guid.CreateVersion7(),
            _today).Value;

        _vehicle.Apply(earlier, _now);

        _vehicle.MaintenanceRules.Single().NextKm.Should().Be(40_000);
    }

    [Fact]
    public void TakeMaintenanceReminders_GivesEachStateOnce()
    {
        _vehicle.PlanMaintenance(_oil, new MaintenanceInterval(10_000, null), _today, 30_000, _today);
        _vehicle.RecordOdometer(39_500, _now);

        _vehicle.TakeMaintenanceReminders(_today, _rules).Should().ContainSingle();
        _vehicle.TakeMaintenanceReminders(_today, _rules).Should().BeEmpty();
        _vehicle.RecordOdometer(41_000, _now);
        _vehicle.TakeMaintenanceReminders(_today, _rules).Should().ContainSingle();
    }

    [Fact]
    public void Paper_RemindsOnEveryDayOfTheRulesOnce_AndSkipsTheMissed()
    {
        var paper = Paper(_today.AddDays(30));

        paper.TryRemind(_today.AddDays(-1), _rules.PaperReminderDays).Should().BeFalse();
        paper.TryRemind(_today, _rules.PaperReminderDays).Should().BeTrue();
        paper.TryRemind(_today.AddDays(1), _rules.PaperReminderDays).Should().BeFalse();
        paper.TryRemind(_today.AddDays(29), _rules.PaperReminderDays).Should().BeTrue();
        paper.TryRemind(_today.AddDays(30), _rules.PaperReminderDays).Should().BeFalse();
        paper.TryRemind(_today.AddDays(31), _rules.PaperReminderDays).Should().BeFalse();
    }

    [Fact]
    public void Paper_Prolonged_RemindsAnew()
    {
        var paper = Paper(_today.AddDays(7));
        paper.TryRemind(_today, _rules.PaperReminderDays).Should().BeTrue();

        paper.Update(new PaperContent(null, null, _today.AddDays(30), null)).IsSuccess.Should().BeTrue();

        paper.TryRemind(_today, _rules.PaperReminderDays).Should().BeTrue();
    }

    [Fact]
    public void Paper_WithoutATerm_NeverReminds() => Paper(null).TryRemind(_today, _rules.PaperReminderDays).Should().BeFalse();

    [Fact]
    public void Event_ServiceWithoutTheKindOfWork_IsRefused() =>
        VehicleEvent.Record(
                _vehicle.Id,
                new VehicleEventContent(VehicleEventKind.Maintenance, null, _today, null, null, null),
                Guid.CreateVersion7(),
                _today)
            .Error.Should().Be(DomainErrors.VehicleEvent.WorkRequired);

    [Theory]
    [InlineData(null, DueState.Fine)]
    [InlineData(31, DueState.Fine)]
    [InlineData(30, DueState.Soon)]
    [InlineData(0, DueState.Soon)]
    [InlineData(-1, DueState.Overdue)]
    public void StateOf_Paper_FollowsTheFirstReminder(int? daysLeft, DueState expected) =>
        TermPaper.StateOf(daysLeft is { } days ? _today.AddDays(days) : null, _today, _rules.PaperWarningDays).Should().Be(expected);

    [Fact]
    public void Rules_RepeatedReminder_AreNotValid()
    {
        (_rules with { PaperReminderDays = [7, 7] }).IsValid().Should().BeFalse();
        (_rules with { PaperReminderDays = [] }).IsValid().Should().BeTrue();
    }
}
