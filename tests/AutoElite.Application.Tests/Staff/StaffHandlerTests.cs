using AutoElite.Application.DrivingPractice;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.DrivingSlots.MoveDrivingSlot;
using AutoElite.Application.DrivingSlots.OfferDrivingSlot;
using AutoElite.Application.Staff;
using AutoElite.Application.Tests.DrivingSlots;
using AutoElite.Application.Users;
using AutoElite.Application.Vehicles;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Application.Tests.Staff;

public class StaffHandlerTests
{
    private static readonly DateOnly _slotDay = DateOnly.FromDateTime(DrivingSlotFixture.SlotStart);
    private static readonly DateOnly _today = DateOnly.FromDateTime(TestData.Now);

    private readonly DrivingSlotFixture _school = new();
    private readonly FakeCurrentUser _administrator;

    public StaffHandlerTests() => _administrator = Seed("administrator@example.com", UserRole.Administrator);

    private Guid InstructorId => _school.Instructor.UserId!.Value;

    private FakeCurrentUser Seed(string email, UserRole role, Guid? branchId = null)
    {
        var user = TestData.NewUser(email, branchId);
        _school.Users.Seed(user);
        _school.Roles.Seed(user.Id, role);

        return new FakeCurrentUser { UserId = user.Id, BranchId = branchId, Roles = new HashSet<UserRole> { role } };
    }

    private Task<Result<AbsenceOutcome>> Enter(
        FakeCurrentUser caller,
        AbsenceKind kind = AbsenceKind.Vacation,
        DateOnly? from = null,
        DateOnly? until = null,
        Guid? standInId = null,
        Guid? userId = null) =>
        _school.Send(new EnterAbsenceCommand(kind, from ?? _slotDay, until ?? from ?? _slotDay, null, standInId, userId), caller);

    private StaffPaper SeedLicence(DateOnly? until)
    {
        var paper = StaffPaper.Add(InstructorId, BuiltInListItems.DrivingLicence.Id, new PaperContent("99 11", null, until, null)).Value;
        _school.StaffPapers.Seed(paper);

        return paper;
    }

    [Fact]
    public async Task InstructorWork_ShowsTheRatingsOnlyToTheAdministrator()
    {
        var other = Seed("other@example.com", UserRole.DrivingInstructor);

        var forAdministrator = await _school.Send(new GetInstructorWorkQuery(InstructorId), _administrator);
        var forInstructor = await _school.Send(new GetInstructorWorkQuery(InstructorId), _school.Instructor);
        var forOther = await _school.Send(new GetInstructorWorkQuery(InstructorId), other);

        forAdministrator.Value.Ratings!.Average.Should().Be(4.5m);
        forInstructor.Value.Should().BeEquivalentTo(new { Students = 3, Ratings = (InstructorRatings?)null });
        forOther.Error.Should().Be(ApplicationErrors.Auth.Forbidden);
    }

    private StaffRow Row(FakeCurrentUser person, UserRole role, params StaffAbsence[] absences) => new(
        new UserListItem(
            person.UserId!.Value, "Ivanov", "Ivan", null, "ivan@example.com", null, null, person.BranchId, null, true, true, [role]),
        [.. _school.StaffPapers.Items.Where(paper => paper.UserId == person.UserId).Select(paper => new StaffPaperRow(paper, 0))],
        [.. absences.Select(absence => new AbsenceRow(absence, "Ivanov Ivan", null))],
        2,
        []);

    [Fact]
    public async Task Vacation_AskedForByTheInstructor_WaitsAndLeavesTheWindowsOpen()
    {
        var slot = _school.SeedSlot();

        var result = await Enter(_school.Instructor);

        result.Value.Status.Should().Be(AbsenceStatus.Requested);
        slot.Status.Should().Be(DrivingSlotStatus.Available);
        _school.Notifications.Items.Should().ContainSingle(item => item.Type == NotificationType.AbsenceRequested)
            .Which.RecipientId.Should().Be(_administrator.UserId!.Value);
    }

    [Fact]
    public async Task Vacation_Approved_ClosesTheWindowsAndTellsTheInstructorAndTheStandIn()
    {
        var slot = _school.SeedSlot();
        var standIn = Seed("second@example.com", UserRole.DrivingInstructor);
        var absenceId = (await Enter(_school.Instructor, standInId: standIn.UserId)).Value.AbsenceId;

        var result = await _school.Send(new DecideAbsenceCommand(absenceId, true), _administrator);

        result.Value.Windows.ClosedWindows.Should().Be(1);
        slot.IsPaused.Should().BeTrue();
        _school.Notifications.Items.Should()
            .ContainSingle(item => item.Type == NotificationType.AbsenceDecided && item.RecipientId == InstructorId)
            .And.ContainSingle(item => item.Type == NotificationType.StandInNamed && item.RecipientId == standIn.UserId);
    }

    [Fact]
    public async Task Vacation_WhenTheSchoolNeedsNoApproval_IsInForceAtOnce()
    {
        _school.Rules(rules => rules);
        _school.Settings.Settings!.UpdateStaffRules(StaffRules.Default with { VacationNeedsApproval = false }).IsSuccess.Should().BeTrue();

        (await Enter(_school.Instructor)).Value.Status.Should().Be(AbsenceStatus.Approved);
    }

    [Fact]
    public async Task SickLeave_IsInForceAtOnceAndLeavesTheBookedLessonsToMove()
    {
        var manager = Seed("manager@example.com", UserRole.Manager);
        var free = _school.SeedSlot();
        _school.SeedBookedSlot(DrivingSlotFixture.SlotStart.AddHours(3));
        var later = _school.SeedSlot(DrivingSlotFixture.SlotStart.AddDays(3));

        var result = await Enter(_school.Instructor, AbsenceKind.SickLeave);

        result.Value.Status.Should().Be(AbsenceStatus.Approved);
        result.Value.Windows.Should().Be(new WindowChangeSummary(1, 0, 1));
        free.IsPaused.Should().BeTrue();
        later.Status.Should().Be(DrivingSlotStatus.Available);
        _school.Notifications.Items.Should()
            .ContainSingle(item => item.Type == NotificationType.DrivingLessonsToMove && item.RecipientId == manager.UserId);
    }

    [Fact]
    public async Task Cancel_OpensTheWindowsOfTheRemainingDays()
    {
        var slot = _school.SeedSlot();
        var absenceId = (await Enter(_school.Instructor, AbsenceKind.SickLeave)).Value.AbsenceId;

        var result = await _school.Send(new CancelAbsenceCommand(absenceId), _school.Instructor);

        result.Value.Windows.OpenedWindows.Should().Be(1);
        slot.Status.Should().Be(DrivingSlotStatus.Available);
    }

    [Fact]
    public async Task Cancel_WhileTheVehicleIsInRepair_KeepsTheWindowClosed()
    {
        var slot = _school.SeedSlot();
        var absenceId = (await Enter(_school.Instructor, AbsenceKind.SickLeave)).Value.AbsenceId;
        await _school.Send(new SendVehicleToRepairCommand(_school.Vehicle.Id, _slotDay, _slotDay.AddDays(1), null), _administrator);

        await _school.Send(new CancelAbsenceCommand(absenceId), _school.Instructor);
        slot.IsPaused.Should().BeTrue();

        await _school.Send(new ReturnVehicleFromRepairCommand(_school.Vehicle.Id), _administrator);
        slot.Status.Should().Be(DrivingSlotStatus.Available);
    }

    [Fact]
    public async Task Change_NewDaysOfAnApprovedVacation_WaitForApprovalAgain()
    {
        var absenceId = (await Enter(_administrator, userId: InstructorId)).Value.AbsenceId;

        var result = await _school.Send(
            new ChangeAbsenceCommand(absenceId, _slotDay, _slotDay.AddDays(2), null, null), _school.Instructor);

        result.Value.Status.Should().Be(AbsenceStatus.Requested);
    }

    [Fact]
    public async Task Enter_ForSomeoneElse_IsForTheAdministratorOnly()
    {
        var manager = Seed("manager@example.com", UserRole.Manager);

        (await Enter(manager, userId: InstructorId)).Error.Should().Be(ApplicationErrors.Auth.Forbidden);
        (await Enter(_administrator, userId: InstructorId)).Value.Status.Should().Be(AbsenceStatus.Approved);
    }

    [Fact]
    public async Task Enter_OverAnotherAbsence_Fails()
    {
        await Enter(_school.Instructor);

        (await Enter(_school.Instructor, AbsenceKind.SickLeave)).Error.Should().Be(ApplicationErrors.Staff.AbsenceOverlaps);
    }

    [Fact]
    public async Task Enter_WithAStudentAsStandIn_Fails()
    {
        var student = Seed("pupil@example.com", UserRole.Student);

        (await Enter(_school.Instructor, standInId: student.UserId)).Error.Should().Be(ApplicationErrors.Staff.NotStaff);
    }

    [Fact]
    public async Task Decide_AbsenceOfSomeoneElseByTheInstructor_IsNotFound()
    {
        var other = Seed("second@example.com", UserRole.DrivingInstructor);
        var absenceId = (await Enter(other)).Value.AbsenceId;

        (await _school.Send(new CancelAbsenceCommand(absenceId), _school.Instructor)).Error
            .Should().Be(ApplicationErrors.NotFound<StaffAbsence>());
    }

    [Fact]
    public async Task Offer_OnADayAway_Fails()
    {
        await Enter(_school.Instructor, AbsenceKind.SickLeave);

        var result = await _school.Send(
            new OfferDrivingSlotCommand(
                _school.Vehicle.Id, DrivingSlotFixture.SlotStart, DrivingSlotFixture.SlotStart.AddHours(1)),
            _school.Instructor);

        result.Error.Should().Be(ApplicationErrors.Staff.InstructorAway);
    }

    [Fact]
    public async Task Move_ToAnInstructorWithAnExpiredLicence_Fails()
    {
        SeedLicence(_slotDay.AddDays(-1));
        var slot = _school.SeedSlot(instructorId: Seed("second@example.com", UserRole.DrivingInstructor).UserId);

        var result = await _school.Send(
            new MoveDrivingSlotCommand(slot.Id, slot.Time.StartUtc, slot.Time.EndUtc, InstructorId), _administrator);

        result.Error.Should().Be(ApplicationErrors.Staff.LicenceExpired);
    }

    [Fact]
    public async Task AddLicence_ThatEndsBeforeTheWindow_ClosesItAndARenewedOneOpensIt()
    {
        var slot = _school.SeedSlot();
        AddStaffPaperCommand Licence(DateOnly until) =>
            new(InstructorId, BuiltInListItems.DrivingLicence.Id, "99 11 123456", null, until, null);

        await _school.Send(Licence(_slotDay.AddDays(-1)), _administrator);
        slot.IsPaused.Should().BeTrue();

        await _school.Send(Licence(_slotDay.AddYears(10)), _administrator);
        slot.Status.Should().Be(DrivingSlotStatus.Available);
    }

    [Fact]
    public async Task UpdateRules_LettingExpiredLicencesTeach_OpensTheWindows()
    {
        var licence = SeedLicence(_slotDay.AddDays(-1));
        var slot = _school.SeedSlot();
        await _school.Send(new UpdateStaffPaperCommand(licence.Id, "99", null, licence.ValidUntil, null), _administrator);
        slot.IsPaused.Should().BeTrue();

        var rules = StaffRulesDetails.From(StaffRules.Default) with { ExpiredLicenceClosesWindows = false };
        (await _school.Send(new UpdateStaffRulesCommand(rules), _administrator)).IsSuccess.Should().BeTrue();

        slot.Status.Should().Be(DrivingSlotStatus.Available);
    }

    [Fact]
    public async Task LookAfterStaff_RemindsTheInstructorAndTheAdministratorOnce()
    {
        SeedLicence(_today.AddDays(20));

        await _school.Send(new LookAfterStaffCommand(), FakeCurrentUser.System(), TestData.Now.AddHours(4));
        await _school.Send(new LookAfterStaffCommand(), FakeCurrentUser.System(), TestData.Now.AddHours(5));

        _school.Notifications.Items.Where(item => item.Type == NotificationType.StaffPaperExpiring)
            .Select(item => item.RecipientId).Should().BeEquivalentTo([InstructorId, _administrator.UserId!.Value]);
        var task = _school.Tasks.Items.Should().ContainSingle().Which;
        task.AssigneeId.Should().Be(InstructorId);
        task.Subject.Should().Be(EntityReference.Create(EntityKind.User, InstructorId).Value);
    }

    [Fact]
    public async Task Preview_CountsWithoutChangingAnything()
    {
        var free = _school.SeedSlot();
        _school.SeedBookedSlot(DrivingSlotFixture.SlotStart.AddHours(3));
        _school.StaffQueries.OpenTasks = 3;

        var result = await _school.Send(new PreviewAbsenceQuery(_slotDay, _slotDay), _school.Instructor);

        result.Value.Should().Be(new AbsencePreview(1, 1, 0, 3));
        free.Status.Should().Be(DrivingSlotStatus.Available);
    }

    [Fact]
    public async Task TypicalWeek_SkipsTheDaysAway()
    {
        await Enter(_school.Instructor, AbsenceKind.SickLeave);
        var week = new TypicalWeekInput(
            90, _school.Vehicle.Id, null, null, false, [new WeeklyWindowItem(_slotDay.DayOfWeek, new TimeOnly(12, 0))]);

        var preview = await _school.Send(new PreviewTypicalWeekQuery(week), _school.Instructor);

        preview.Value.Skipped.Should().ContainSingle().Which.Reason.Should().Be(WindowSkipReason.InstructorUnavailable);
    }

    [Fact]
    public async Task Card_IsForTheAdministratorAndOneselfWithTheReasonHiddenFromTheManager()
    {
        SeedLicence(_today.AddDays(5));
        var absence = StaffAbsence.Enter(
            InstructorId, AbsenceKind.SickLeave, new AbsencePlan(_today, _today.AddDays(2), "Flu", null), false, InstructorId).Value;
        _school.StaffQueries.Rows.Add(Row(_school.Instructor, UserRole.DrivingInstructor, absence));

        var own = (await _school.Send(new GetStaffCardQuery(), _school.Instructor)).Value;
        var managers = (await _school.Send(
            new GetStaffCardQuery(InstructorId), Seed("manager@example.com", UserRole.Manager))).Value;

        own.Person.IsAway.Should().BeTrue();
        own.Person.Papers.Should().ContainSingle().Which.State.Should().Be(DueState.Soon);
        own.Absences.Should().ContainSingle().Which.Comment.Should().Be("Flu");
        managers.Person.IsAway.Should().BeTrue();
        managers.Person.Papers.Should().BeEmpty();
        managers.Absences.Should().ContainSingle().Which.Kind.Should().BeNull();
        (await _school.Send(new GetStaffCardQuery(InstructorId), Seed("second@example.com", UserRole.DrivingInstructor))).Error
            .Should().Be(ApplicationErrors.NotFound<User>());
    }

    [Fact]
    public async Task Absences_AnInstructorSeesOnlyTheirOwn()
    {
        await _school.Send(new GetAbsencesQuery(UserId: _administrator.UserId), _school.Instructor);

        _school.StaffQueries.LastAbsenceCall!.Value.Filter.UserId.Should().Be(InstructorId);
    }

    [Fact]
    public async Task ReplacementInstructors_PutTheStandInFirstAndLeaveOutTheBusyAndTheAbsent()
    {
        var slot = _school.SeedBookedSlot();
        var own = Seed("own@example.com", UserRole.DrivingInstructor);
        var standIn = Seed("stand-in@example.com", UserRole.DrivingInstructor);
        var busy = Seed("busy@example.com", UserRole.DrivingInstructor);
        var absent = Seed("absent@example.com", UserRole.DrivingInstructor);
        _school.SeedOwnInstructor(_school.Contract, own.UserId!.Value);
        await Enter(_school.Instructor, AbsenceKind.SickLeave, standInId: standIn.UserId);
        _school.SlotQueries.BusyInstructorIds.Add(busy.UserId!.Value);
        var absence = StaffAbsence.Enter(
            absent.UserId!.Value, AbsenceKind.Other, new AbsencePlan(_slotDay, _slotDay, null, null), false, absent.UserId.Value).Value;
        _school.StaffQueries.Rows.AddRange(
        [
            Row(_school.Instructor, UserRole.DrivingInstructor), Row(own, UserRole.DrivingInstructor),
            Row(standIn, UserRole.DrivingInstructor), Row(busy, UserRole.DrivingInstructor),
            Row(absent, UserRole.DrivingInstructor, absence)
        ]);

        var result = await _school.Send(new GetReplacementInstructorsQuery(slot.Id), _administrator);

        result.Value.Select(item => item.Instructor.Id).Should().Equal(standIn.UserId!.Value, own.UserId!.Value);
        result.Value[0].IsStandIn.Should().BeTrue();
        result.Value[1].IsOwn.Should().BeTrue();
    }
}
