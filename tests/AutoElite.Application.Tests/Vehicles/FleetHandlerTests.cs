using AutoElite.Application.DrivingSlots;
using AutoElite.Application.DrivingSlots.CancelDrivingBooking;
using AutoElite.Application.DrivingSlots.CompleteDrivingLesson;
using AutoElite.Application.DrivingSlots.OfferDrivingSlot;
using AutoElite.Application.Tests.DrivingSlots;
using AutoElite.Application.Vehicles;
using AutoElite.Application.Vehicles.DeactivateVehicle;
using AutoElite.Application.Vehicles.ReactivateVehicle;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Application.Tests.Vehicles;

public class FleetHandlerTests
{
    private static readonly DateOnly _slotDay = DateOnly.FromDateTime(DrivingSlotFixture.SlotStart);
    private static readonly DateOnly _today = DateOnly.FromDateTime(TestData.Now);

    private readonly DrivingSlotFixture _school = new();
    private readonly FakeCurrentUser _administrator;

    public FleetHandlerTests()
    {
        var user = TestData.NewUser("administrator@example.com");
        _school.Users.Seed(user);
        _school.Roles.Seed(user.Id, UserRole.Administrator);
        _administrator = new FakeCurrentUser { UserId = user.Id, Roles = new HashSet<UserRole> { UserRole.Administrator } };
    }

    private Vehicle Vehicle => _school.Vehicle;

    private Guid InstructorId => _school.Instructor.UserId!.Value;

    private VehiclePaper SeedInsurance(DateOnly? until)
    {
        var paper = VehiclePaper.Add(Vehicle.Id, BuiltInListItems.Insurance.Id, new PaperContent("XXX 1", null, until, null)).Value;
        _school.Papers.Seed(paper);

        return paper;
    }

    private Task<Result<WindowChangeSummary>> Repair(DateOnly from, DateOnly until) =>
        _school.Send(new SendVehicleToRepairCommand(Vehicle.Id, from, until, "Clutch"), _administrator);

    private void Rules(Func<FleetRules, FleetRules> change)
    {
        _school.Rules(rules => rules);
        _school.Settings.Settings!.UpdateFleetRules(change(FleetRules.Default)).IsSuccess.Should().BeTrue();
    }

    private static VehicleEventInput Entry(
        VehicleEventKind kind = VehicleEventKind.Other, Guid? workId = null, int? odometerKm = null, decimal? cost = null) =>
        new(kind, workId, _today, odometerKm, cost, "Done");

    [Fact]
    public async Task SendToRepair_ClosesFreeWindowsAndLeavesTheBookedToMove()
    {
        var free = _school.SeedSlot();
        var booked = _school.SeedBookedSlot(DrivingSlotFixture.SlotStart.AddHours(3));
        var later = _school.SeedSlot(DrivingSlotFixture.SlotStart.AddDays(5));

        var result = await Repair(_slotDay, _slotDay.AddDays(1));

        result.Value.Should().Be(new WindowChangeSummary(1, 0, 1));
        free.IsPaused.Should().BeTrue();
        free.Status.Should().Be(DrivingSlotStatus.Withdrawn);
        booked.Status.Should().Be(DrivingSlotStatus.Booked);
        later.Status.Should().Be(DrivingSlotStatus.Available);
    }

    [Fact]
    public async Task SendToRepair_WithBookedLessons_TellsTheOfficeButNotTheCaller()
    {
        var manager = TestData.NewUser("manager@example.com");
        _school.Users.Seed(manager);
        _school.Roles.Seed(manager.Id, UserRole.Manager);
        _school.SeedBookedSlot();

        await Repair(_slotDay, _slotDay.AddDays(1));

        var notification = _school.Notifications.Items.Should().ContainSingle().Which;
        notification.RecipientId.Should().Be(manager.Id);
        notification.Type.Should().Be(NotificationType.DrivingLessonsToMove);
    }

    [Fact]
    public async Task Preview_CountsWithoutChangingAnything()
    {
        var free = _school.SeedSlot();
        _school.SeedBookedSlot(DrivingSlotFixture.SlotStart.AddHours(3));

        var result = await _school.Send(new PreviewVehicleRepairQuery(Vehicle.Id, _slotDay, _slotDay.AddDays(1)), _administrator);

        result.Value.Should().Be(new WindowChangeSummary(1, 0, 1));
        free.Status.Should().Be(DrivingSlotStatus.Available);
        Vehicle.RepairFrom.Should().BeNull();
    }

    [Fact]
    public async Task ReturnFromRepair_OpensTheWindowsClosedForIt()
    {
        var slot = _school.SeedSlot();
        await Repair(_slotDay, _slotDay.AddDays(1));

        var result = await _school.Send(new ReturnVehicleFromRepairCommand(Vehicle.Id), _administrator);

        result.Value.OpenedWindows.Should().Be(1);
        slot.Status.Should().Be(DrivingSlotStatus.Available);
        slot.IsPaused.Should().BeFalse();
    }

    [Fact]
    public async Task ReturnFromRepair_TimeGivenToAnotherWindow_KeepsTheOldOneClosed()
    {
        var slot = _school.SeedSlot();
        await Repair(_slotDay, _slotDay.AddDays(1));
        var spare = DrivingSlotFixture.CreateVehicle("B456CD96", null);
        _school.Vehicles.Seed(spare);
        _school.SeedSlot(vehicle: spare);

        await _school.Send(new ReturnVehicleFromRepairCommand(Vehicle.Id), _administrator);

        slot.IsPaused.Should().BeTrue();
    }

    [Fact]
    public async Task ReturnFromRepair_WindowWithdrawnByThePerson_StaysWithdrawn()
    {
        var slot = _school.SeedSlot();
        slot.Withdraw(_administrator.UserId, "Not needed", TestData.Now).IsSuccess.Should().BeTrue();
        await Repair(_slotDay, _slotDay.AddDays(1));

        await _school.Send(new ReturnVehicleFromRepairCommand(Vehicle.Id), _administrator);

        slot.Status.Should().Be(DrivingSlotStatus.Withdrawn);
    }

    [Fact]
    public async Task Offer_OnADayOfARepair_IsRefused()
    {
        await Repair(_slotDay, _slotDay.AddDays(1));

        var result = await Offer();

        result.Error.Should().Be(DomainErrors.Vehicle.InRepair);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Offer_AfterTheInsuranceEnds_FollowsTheRuleOfTheSchool(bool closesWindows, bool isOffered)
    {
        Rules(rules => rules with { ExpiredInsuranceClosesWindows = closesWindows });
        SeedInsurance(_slotDay.AddDays(-1));

        var result = await Offer();

        result.IsSuccess.Should().Be(isOffered);
        if (!isOffered)
            result.Error.Should().Be(DomainErrors.Vehicle.InsuranceExpired);
    }

    [Fact]
    public async Task Offer_VehicleWithoutRecordedInsurance_IsNotLimited()
    {
        var result = await Offer();

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task AddPaper_NewInsurance_OpensTheWindowsClosedWhenTheOldOneEnded()
    {
        var ended = SeedInsurance(_slotDay.AddDays(-1));
        var slot = _school.SeedSlot();
        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System());
        slot.IsPaused.Should().BeTrue();

        var result = await _school.Send(
            new AddVehiclePaperCommand(Vehicle.Id, BuiltInListItems.Insurance.Id, "XXX 2", null, _slotDay.AddYears(1), null),
            _administrator);

        result.IsSuccess.Should().BeTrue();
        slot.Status.Should().Be(DrivingSlotStatus.Available);
        _school.Papers.Items.Should().HaveCount(2).And.Contain(ended);
    }

    [Fact]
    public async Task UpdatePaper_ShorterInsurance_ClosesTheWindowsAfterIt()
    {
        var paper = SeedInsurance(_slotDay.AddDays(10));
        var slot = _school.SeedSlot();

        await _school.Send(new UpdateVehiclePaperCommand(paper.Id, "XXX 1", null, _slotDay.AddDays(-1), null), _administrator);

        slot.IsPaused.Should().BeTrue();
    }

    [Fact]
    public async Task DeletePaper_TheLaterInsurance_ReturnsToTheEarlier()
    {
        SeedInsurance(_slotDay.AddDays(-1));
        var later = SeedInsurance(_slotDay.AddDays(30));
        var slot = _school.SeedSlot();

        await _school.Send(new DeleteVehiclePaperCommand(later.Id), _administrator);

        slot.IsPaused.Should().BeTrue();
        _school.Papers.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task AddPaper_KindOfAnotherList_IsRefused()
    {
        var result = await _school.Send(
            new AddVehiclePaperCommand(Vehicle.Id, BuiltInListItems.OilChange.Id, null, null, null, null), _administrator);

        result.IsFailure.Should().BeTrue();
        _school.Papers.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Deactivate_ClosesTheWindows_AndReactivateOpensThem()
    {
        var slot = _school.SeedSlot();

        (await _school.Send(new DeactivateVehicleCommand(Vehicle.Id), _administrator)).IsSuccess.Should().BeTrue();
        slot.IsPaused.Should().BeTrue();

        (await _school.Send(new ReactivateVehicleCommand(Vehicle.Id), _administrator)).IsSuccess.Should().BeTrue();
        slot.Status.Should().Be(DrivingSlotStatus.Available);
    }

    [Fact]
    public async Task Reactivate_VehicleInService_ReturnsAlreadyActive()
    {
        var result = await _school.Send(new ReactivateVehicleCommand(Vehicle.Id), _administrator);

        result.Error.Should().Be(DomainErrors.Vehicle.AlreadyActive);
    }

    [Fact]
    public async Task AssignInstructor_GivesTheVehicle_AndEmptySharesIt()
    {
        (await _school.Send(new AssignVehicleInstructorCommand(Vehicle.Id, InstructorId), _administrator)).IsSuccess.Should().BeTrue();
        Vehicle.InstructorId.Should().Be(InstructorId);

        await _school.Send(new AssignVehicleInstructorCommand(Vehicle.Id, null), _administrator);
        Vehicle.InstructorId.Should().BeNull();
    }

    [Fact]
    public async Task AssignInstructor_SomeoneWhoDoesNotTeachDriving_IsRefused()
    {
        var result = await _school.Send(
            new AssignVehicleInstructorCommand(Vehicle.Id, _administrator.UserId), _administrator);

        result.IsFailure.Should().BeTrue();
        Vehicle.InstructorId.Should().BeNull();
    }

    [Fact]
    public async Task RecordOdometer_ByTheInstructorOfTheVehicle_KeepsIt()
    {
        Vehicle.AssignTo(InstructorId);

        var result = await _school.Send(new RecordVehicleOdometerCommand(Vehicle.Id, 42_000), _school.Instructor);

        result.IsSuccess.Should().BeTrue();
        Vehicle.OdometerKm.Should().Be(42_000);
    }

    [Fact]
    public async Task RecordOdometer_ByAnotherInstructor_IsForbidden()
    {
        var result = await _school.Send(new RecordVehicleOdometerCommand(Vehicle.Id, 42_000), _school.Instructor);

        result.Error.Should().Be(ApplicationErrors.Auth.Forbidden);
    }

    [Fact]
    public async Task RecordOdometer_CorrectionByAnInstructor_IsForbidden()
    {
        Vehicle.AssignTo(InstructorId);
        Vehicle.RecordOdometer(50_000, TestData.Now);

        var result = await _school.Send(new RecordVehicleOdometerCommand(Vehicle.Id, 42_000, true), _school.Instructor);

        result.Error.Should().Be(ApplicationErrors.Auth.Forbidden);
        (await _school.Send(new RecordVehicleOdometerCommand(Vehicle.Id, 42_000, true), _administrator)).IsSuccess.Should().BeTrue();
        Vehicle.OdometerKm.Should().Be(42_000);
    }

    [Fact]
    public async Task RecordEvent_Service_CountsTheNextOneFromIt()
    {
        Vehicle.PlanMaintenance(
            BuiltInListItems.OilChange.Id, new MaintenanceInterval(10_000, null), _today.AddYears(-1), 30_000, _today);

        var result = await _school.Send(
            new RecordVehicleEventCommand(
                Vehicle.Id, Entry(VehicleEventKind.Maintenance, BuiltInListItems.OilChange.Id, 41_000, 4_500m)),
            _administrator);

        result.IsSuccess.Should().BeTrue();
        Vehicle.OdometerKm.Should().Be(41_000);
        Vehicle.MaintenanceRules.Single().NextKm.Should().Be(51_000);
        _school.VehicleEvents.Items.Single().Cost!.Amount.Should().Be(4_500m);
    }

    [Fact]
    public async Task RecordEvent_SentAgainWithItsIdentifier_IsRecordedOnce()
    {
        var entry = Entry() with { EventId = Guid.NewGuid() };

        var first = await _school.Send(new RecordVehicleEventCommand(Vehicle.Id, entry), _administrator);
        var second = await _school.Send(new RecordVehicleEventCommand(Vehicle.Id, entry), _administrator);

        first.Value.Should().Be(entry.EventId!.Value);
        second.Value.Should().Be(first.Value);
        _school.VehicleEvents.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task RecordEvent_NegativeCost_IsRefused()
    {
        var result = await _school.Send(new RecordVehicleEventCommand(Vehicle.Id, Entry(cost: -1)), _administrator);

        result.Error.Should().Be(DomainErrors.VehicleEvent.CostNegative);
    }

    [Fact]
    public async Task RecordEvent_SchoolThatKeepsTheJournalInTheOffice_ForbidsTheInstructor()
    {
        Vehicle.AssignTo(InstructorId);
        Rules(rules => rules with { InstructorsKeepJournal = false });

        var result = await _school.Send(new RecordVehicleEventCommand(Vehicle.Id, Entry()), _school.Instructor);

        result.Error.Should().Be(ApplicationErrors.Auth.Forbidden);
    }

    [Fact]
    public async Task ChangeEvent_InstructorChangesOnlyTheirOwn()
    {
        Vehicle.AssignTo(InstructorId);
        var own = await _school.Send(new RecordVehicleEventCommand(Vehicle.Id, Entry()), _school.Instructor);
        var ofOffice = await _school.Send(new RecordVehicleEventCommand(Vehicle.Id, Entry()), _administrator);

        (await _school.Send(new UpdateVehicleEventCommand(own.Value, Entry(odometerKm: 10)), _school.Instructor))
            .IsSuccess.Should().BeTrue();
        (await _school.Send(new DeleteVehicleEventCommand(ofOffice.Value), _school.Instructor))
            .Error.Should().Be(ApplicationErrors.Auth.Forbidden);
        (await _school.Send(new DeleteVehicleEventCommand(own.Value), _school.Instructor)).IsSuccess.Should().BeTrue();
        _school.VehicleEvents.Items.Should().ContainSingle(entry => entry.Id == ofOffice.Value);
    }

    [Fact]
    public async Task LookAfterFleet_RemindsOnceForEachDayOfTheRules()
    {
        Vehicle.AssignTo(InstructorId);
        SeedInsurance(_today.AddDays(30));
        var morning = TestData.Now.Date.AddHours(12);

        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning);
        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning.AddHours(1));

        _school.Notifications.Items.Should().HaveCount(2)
            .And.OnlyContain(notification => notification.Type == NotificationType.VehiclePaperExpiring);
        _school.Notifications.Items.Select(notification => notification.RecipientId)
            .Should().BeEquivalentTo([_administrator.UserId!.Value, InstructorId]);

        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning.AddDays(23));
        _school.Notifications.Items.Should().HaveCount(4);
    }

    [Fact]
    public async Task LookAfterFleet_RemindsOfAServiceWhenItIsNearAndWhenItIsOverdue()
    {
        Vehicle.PlanMaintenance(
            BuiltInListItems.OilChange.Id, new MaintenanceInterval(10_000, null), _today.AddDays(-30), 30_000, _today);
        Vehicle.RecordOdometer(39_500, TestData.Now);
        var morning = TestData.Now.Date.AddHours(12);

        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning);
        Vehicle.RecordOdometer(40_100, TestData.Now.AddHours(1));
        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning.AddHours(1));
        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning.AddHours(2));

        _school.Notifications.Items.Should().HaveCount(2)
            .And.OnlyContain(notification => notification.Type == NotificationType.VehicleMaintenanceDue);
    }

    [Fact]
    public async Task LookAfterFleet_SetsOneTaskForAnEndingPaper_AndClosesItOnceThePaperIsRenewed()
    {
        SeedInsurance(_today.AddDays(30));
        var morning = TestData.Now.Date.AddHours(12);

        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning);
        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning.AddDays(23));
        var task = _school.Tasks.Items.Should().ContainSingle().Which;
        var wasOpen = task.Status;
        SeedInsurance(_today.AddDays(400));
        _school.Papers.Remove(_school.Papers.Items[0]);
        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning.AddDays(24));

        wasOpen.Should().Be(StaffTaskStatus.New);
        task.AssigneeId.Should().Be(_administrator.UserId!.Value);
        task.SetByUserId.Should().BeNull();
        task.Priority.Should().Be(TaskPriority.High);
        task.Subject.Should().Be(EntityReference.Create(EntityKind.Vehicle, Vehicle.Id).Value);
        task.Title.Should().StartWith("Продлить: ОСАГО, Lada Vesta");
        task.Status.Should().Be(StaffTaskStatus.Done);
    }

    [Fact]
    public async Task LookAfterFleet_TaskClosedWithoutTheReason_ComesBackWithTheNextReminder()
    {
        SeedInsurance(_today.AddDays(30));
        var morning = TestData.Now.Date.AddHours(12);
        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning);
        _school.Tasks.Items[0].Complete(_administrator.UserId, morning).IsSuccess.Should().BeTrue();

        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning.AddDays(1));
        _school.Tasks.Items.Should().ContainSingle();
        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning.AddDays(23));

        _school.Tasks.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task LookAfterFleet_GivesAServiceToTheInstructorOfTheVehicle()
    {
        Vehicle.AssignTo(InstructorId);
        Vehicle.PlanMaintenance(
            BuiltInListItems.OilChange.Id, new MaintenanceInterval(10_000, null), _today.AddDays(-30), 30_000, _today);
        Vehicle.RecordOdometer(39_500, TestData.Now);
        var morning = TestData.Now.Date.AddHours(12);

        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), morning);

        var task = _school.Tasks.Items.Should().ContainSingle().Which;
        task.AssigneeId.Should().Be(InstructorId);
        DateOnly.FromDateTime(task.DueAtUtc).Should().Be(_today.AddDays(7));
    }

    [Fact]
    public async Task LookAfterFleet_ServiceNearByKilometres_IsDueInAWeekAndNotOnItsDistantDay()
    {
        Vehicle.PlanMaintenance(
            BuiltInListItems.OilChange.Id, new MaintenanceInterval(10_000, 12), _today.AddDays(-30), 30_000, _today);
        Vehicle.RecordOdometer(39_500, TestData.Now);

        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System(), TestData.Now.Date.AddHours(12));

        var task = _school.Tasks.Items.Should().ContainSingle().Which;
        DateOnly.FromDateTime(task.DueAtUtc).Should().Be(_today.AddDays(7));
    }

    [Fact]
    public async Task LookAfterFleet_RepairThatGoesOn_KeepsTheWindowsOfTheDayClosed()
    {
        await Repair(_today.AddDays(-3), _today);
        var slot = _school.SeedSlot(TestData.Now.AddHours(3));

        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System());

        slot.IsPaused.Should().BeTrue();
    }

    [Fact]
    public async Task CancelBooking_OnADayOfARepair_DoesNotOfferTheWindow()
    {
        var slot = _school.SeedBookedSlot();
        await Repair(_slotDay, _slotDay.AddDays(1));

        var result = await _school.Send(new CancelDrivingBookingCommand(slot.Id, "Repair"), _administrator);

        result.IsSuccess.Should().BeTrue();
        slot.IsPaused.Should().BeTrue();
    }

    [Fact]
    public async Task CompleteLesson_TakesTheMileageOverToTheVehicle()
    {
        var slot = _school.SeedBookedSlot();

        var result = await Complete(slot, 42_100);

        result.IsSuccess.Should().BeTrue();
        Vehicle.OdometerKm.Should().Be(42_100);
    }

    [Fact]
    public async Task CompleteLesson_SchoolThatAsksForTheMileage_RequiresIt()
    {
        Rules(rules => rules with { OdometerRequired = true });
        var slot = _school.SeedBookedSlot();

        (await Complete(slot, null)).Error.Should().Be(ApplicationErrors.DrivingSlot.OdometerRequired);
        slot.Status.Should().Be(DrivingSlotStatus.Booked);
    }

    [Fact]
    public async Task UpdateFleetRules_TurnsTheInsuranceRuleOff_OpensTheWindows()
    {
        SeedInsurance(_slotDay.AddDays(-1));
        var slot = _school.SeedSlot();
        await _school.Send(new LookAfterFleetCommand(), FakeCurrentUser.System());

        var rules = FleetRulesDetails.From(FleetRules.Default with { ExpiredInsuranceClosesWindows = false });
        var result = await _school.Send(new UpdateFleetRulesCommand(rules), _administrator);

        result.IsSuccess.Should().BeTrue();
        slot.Status.Should().Be(DrivingSlotStatus.Available);
    }

    private Task<Result<Guid>> Offer() =>
        _school.Send(
            new OfferDrivingSlotCommand(
                Vehicle.Id, DrivingSlotFixture.SlotStart, DrivingSlotFixture.SlotStart.AddHours(2), InstructorId: InstructorId),
            _administrator);

    private Task<Result> Complete(DrivingSlot slot, int? odometerKm) =>
        _school.Send(
            new CompleteDrivingLessonCommand(slot.Id, 2, OdometerKm: odometerKm),
            _school.Instructor,
            slot.Time.EndUtc.AddMinutes(1));
}
