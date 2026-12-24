using AutoElite.Application.DrivingPractice;
using AutoElite.Application.DrivingSlots.BookDrivingSlot;
using AutoElite.Application.DrivingSlots.CancelDrivingBooking;
using AutoElite.Application.DrivingSlots.ForgiveMissedLesson;
using AutoElite.Application.DrivingSlots.MoveDrivingSlot;
using AutoElite.Application.DrivingSlots.OfferDrivingSlot;
using AutoElite.Application.Tests.DrivingSlots;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Application.Tests.DrivingPractice;

/// <summary>
/// The rules of the practice around the slots: the limits of students, the own instructor, the waiting list, the typical
/// week, moving a lesson and giving back what a missed one cost. The school is in Moscow, three hours ahead of UTC.
/// </summary>
public class DrivingPracticeHandlerTests
{
    private static readonly DateTime _start = DrivingSlotFixture.SlotStart;

    private static readonly DayOfWeek[] _everyDay = Enum.GetValues<DayOfWeek>();

    private readonly DrivingSlotFixture _fixture = new();

    private Guid InstructorId => _fixture.Instructor.UserId!.Value;

    private Task<Result> Book(DrivingSlot slot, FakeCurrentUser? caller = null, Contract? contract = null, string? comment = null) =>
        _fixture.Send(new BookDrivingSlotCommand(slot.Id, (contract ?? _fixture.Contract).Id, comment), caller ?? _fixture.Student);

    private Task<Result> Join(Contract contract, Guid? instructorId = null) =>
        _fixture.Send(
            new JoinWaitingListCommand(
                contract.Id, instructorId, _everyDay, new TimeOnly(6, 0), new TimeOnly(23, 0), DateOnly.FromDateTime(_start).AddDays(5)),
            DrivingSlotFixture.StudentOf(contract));

    private static TypicalWeekInput Week(Guid vehicleId, params WeeklyWindowItem[] windows) =>
        new(90, vehicleId, null, "At the school", false, windows);

    [Fact]
    public async Task Book_ThirdLessonAheadOfTheStudent_ReturnsTooManyBookings()
    {
        _fixture.SeedBookedSlot(_start);
        _fixture.SeedBookedSlot(_start.AddDays(1));
        var slot = _fixture.SeedSlot(_start.AddDays(7));

        var result = await Book(slot);

        result.Error.Should().Be(DomainErrors.DrivingSlot.TooManyActiveBookings);
    }

    [Fact]
    public async Task Book_ThirdLessonAheadByTheOwnInstructor_BooksWithTheComment()
    {
        _fixture.SeedOwnInstructor(_fixture.Contract, InstructorId);
        _fixture.SeedBookedSlot(_start);
        _fixture.SeedBookedSlot(_start.AddDays(1));
        var slot = _fixture.SeedSlot(_start.AddDays(7));

        var result = await Book(slot, _fixture.Instructor, comment: "The exam route");

        result.IsSuccess.Should().BeTrue();
        slot.CurrentBooking!.BookingComment.Should().Be("The exam route");
        slot.CurrentBooking.BookedByUserId.Should().Be(InstructorId);
    }

    [Fact]
    public async Task Book_InstructorForAStudentOfAnother_ReturnsNotYourStudent()
    {
        var slot = _fixture.SeedSlot();

        var result = await Book(slot, _fixture.Instructor);

        result.Error.Should().Be(ApplicationErrors.DrivingPractice.NotYourStudent);
    }

    [Fact]
    public async Task Book_AnotherInstructorWhileOnlyTheOwnIsAllowed_IsRefused()
    {
        var other = _fixture.SeedInstructor("other@example.com");
        _fixture.SeedOwnInstructor(_fixture.Contract, other.UserId!.Value);
        _fixture.Rules(rules => rules with { InstructorChoice = InstructorChoice.OwnOnly });
        var slot = _fixture.SeedSlot();

        var result = await Book(slot);

        result.IsFailure.Should().BeTrue();
        slot.Status.Should().Be(DrivingSlotStatus.Booked, "the change is not saved when the command fails");
    }

    [Fact]
    public async Task ChooseOwnInstructor_ByTheStudent_KeepsTheReason()
    {
        var other = _fixture.SeedInstructor("other@example.com");
        _fixture.SeedOwnInstructor(_fixture.Contract, InstructorId);

        var result = await _fixture.Send(
            new ChooseOwnInstructorCommand(_fixture.Contract.Id, other.UserId!.Value, "Another part of the city"), _fixture.Student);

        result.IsSuccess.Should().BeTrue();
        var profile = _fixture.Profiles.Items.Should().ContainSingle().Which;
        profile.InstructorId.Should().Be(other.UserId);
        profile.InstructorChanges.Should().HaveCount(2);
        profile.InstructorChanges[^1].Reason.Should().Be("Another part of the city");
    }

    [Fact]
    public async Task ChooseOwnInstructor_StudentWhileTheSchoolForbidsIt_IsRefused()
    {
        _fixture.Rules(rules => rules with { StudentChangesInstructor = false });

        var byStudent = await _fixture.Send(new ChooseOwnInstructorCommand(_fixture.Contract.Id, InstructorId), _fixture.Student);
        var byManager = await _fixture.Send(new ChooseOwnInstructorCommand(_fixture.Contract.Id, InstructorId), TestData.Manager(null));

        byStudent.IsFailure.Should().BeTrue();
        byManager.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task TakeStudent_WhoAlreadyHasAnInstructor_IsRefused()
    {
        var other = _fixture.SeedInstructor("other@example.com");
        _fixture.SeedOwnInstructor(_fixture.Contract, other.UserId!.Value);

        var result = await _fixture.Send(new TakeStudentCommand(_fixture.Contract.Id), _fixture.Instructor);

        result.IsFailure.Should().BeTrue();
        _fixture.Profiles.Items.Single().InstructorId.Should().Be(other.UserId);
    }

    [Fact]
    public async Task ReleaseStudent_OwnStudentWithAReason_LeavesThemWithoutAnInstructor()
    {
        _fixture.SeedOwnInstructor(_fixture.Contract, InstructorId);

        var result = await _fixture.Send(new ReleaseStudentCommand(_fixture.Contract.Id, "Going on leave"), _fixture.Instructor);

        result.IsSuccess.Should().BeTrue();
        _fixture.Profiles.Items.Single().InstructorId.Should().BeNull();
    }

    [Fact]
    public async Task WaitingList_NewWindow_IsHeldForTheFirstStudentWhoWaits()
    {
        await Join(_fixture.Contract);

        await _fixture.Send(
            new OfferDrivingSlotCommand(_fixture.Vehicle.Id, _start, _start.AddHours(2)), _fixture.Instructor);

        var slot = _fixture.Slots.Items.Should().ContainSingle().Which;
        slot.HeldForStudentId.Should().Be(_fixture.Contract.StudentId);
        slot.HeldUntilUtc.Should().Be(TestData.Now.AddMinutes(30));
        _fixture.WaitingList.Items.Single().OfferedSlotId.Should().Be(slot.Id);
    }

    [Fact]
    public async Task WaitingList_HoldRanOut_OffersTheWindowToTheNextStudent()
    {
        var second = _fixture.SeedContract("second@example.com", Transmission.Manual);
        await Join(_fixture.Contract);
        await Join(second);
        var slot = _fixture.SeedSlot();
        await _fixture.Send(new RunWaitingListCommand(), FakeCurrentUser.System());
        var first = slot.HeldForStudentId;

        await _fixture.Send(new RunWaitingListCommand(), FakeCurrentUser.System(), TestData.Now.AddMinutes(31));

        first.Should().Be(_fixture.Contract.StudentId);
        slot.HeldForStudentId.Should().Be(second.StudentId);
    }

    [Fact]
    public async Task WaitingList_StudentCancels_IsNotOfferedTheSameWindowAgain()
    {
        var slot = _fixture.SeedBookedSlot();
        await Join(_fixture.Contract);

        await _fixture.Send(new CancelDrivingBookingCommand(slot.Id, "Another time suits better"), _fixture.Student);
        await _fixture.Send(new RunWaitingListCommand(), FakeCurrentUser.System(), TestData.Now.AddMinutes(1));

        slot.Status.Should().Be(DrivingSlotStatus.Available);
        slot.HeldForStudentId.Should().BeNull();
    }

    [Fact]
    public async Task WaitingList_StudentBooksTheOfferedWindow_LeavesTheList()
    {
        await Join(_fixture.Contract);
        var slot = _fixture.SeedSlot();
        await _fixture.Send(new RunWaitingListCommand(), FakeCurrentUser.System());

        var result = await Book(slot);

        result.IsSuccess.Should().BeTrue();
        _fixture.WaitingList.Items.Single().Status.Should().Be(WaitingListStatus.Booked);
    }

    [Fact]
    public async Task WaitingList_WindowSoon_IsAnnouncedToEverybodyWithoutAHold()
    {
        await Join(_fixture.Contract);
        await Join(_fixture.SeedContract("second@example.com", Transmission.Manual));
        var slot = _fixture.SeedSlot(TestData.Now.AddHours(2));

        await _fixture.Send(new RunWaitingListCommand(), FakeCurrentUser.System());

        slot.HeldForStudentId.Should().BeNull();
        _fixture.WaitingList.Items.Should().OnlyContain(entry => entry.WasOffered(slot.Id));
    }

    [Fact]
    public async Task Join_WhileTheSchoolKeepsNoList_IsRefused()
    {
        _fixture.Rules(rules => rules with { WaitingList = false });

        var result = await Join(_fixture.Contract);

        result.IsFailure.Should().BeTrue();
        _fixture.WaitingList.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Move_BookedLessonByTheOffice_ChangesTheTimeAndTheInstructor()
    {
        var slot = _fixture.SeedBookedSlot();
        var other = _fixture.SeedInstructor("other@example.com");

        var result = await _fixture.Send(
            new MoveDrivingSlotCommand(slot.Id, _start.AddHours(3), _start.AddHours(5), other.UserId), TestData.Manager(null));

        result.IsSuccess.Should().BeTrue();
        slot.InstructorId.Should().Be(other.UserId!.Value);
        slot.Time.StartUtc.Should().Be(_start.AddHours(3));
        slot.CurrentBooking!.StudentId.Should().Be(_fixture.Contract.StudentId);
    }

    [Fact]
    public async Task Move_InstructorToAnotherInstructor_IsRefused()
    {
        var slot = _fixture.SeedBookedSlot();
        var other = _fixture.SeedInstructor("other@example.com");

        var result = await _fixture.Send(
            new MoveDrivingSlotCommand(slot.Id, _start, _start.AddHours(2), other.UserId), _fixture.Instructor);

        result.Error.Should().Be(ApplicationErrors.DrivingPractice.OnlyOfficeChangesInstructor);
    }

    [Fact]
    public async Task Move_OntoABusyTime_ReturnsTimeConflict()
    {
        _fixture.SeedSlot(_start.AddHours(4));
        var slot = _fixture.SeedSlot();

        var result = await _fixture.Send(
            new MoveDrivingSlotCommand(slot.Id, _start.AddHours(3), _start.AddHours(5)), _fixture.Instructor);

        result.Error.Should().Be(ApplicationErrors.DrivingSlot.TimeConflict);
    }

    [Fact]
    public async Task Forgive_LateCancellation_GivesTheHoursBack()
    {
        var slot = _fixture.SeedBookedSlot();
        await _fixture.Send(new CancelDrivingBookingCommand(slot.Id, "Ill"), _fixture.Student, _start.AddHours(-2));

        var result = await _fixture.Send(
            new ForgiveMissedLessonCommand(slot.Id, slot.Bookings[0].Id, "Brought a certificate"), TestData.Manager(null), _start);

        result.IsSuccess.Should().BeTrue();
        _fixture.Contract.BurnedPracticeHours.Should().Be(0m);
        slot.Bookings[0].ForgivenessReason.Should().Be("Brought a certificate");
    }

    [Fact]
    public async Task Forgive_ManagerWhoseSchoolForbidsManagingBookings_ReturnsPermissionNotGranted()
    {
        var slot = _fixture.SeedBookedSlot();
        await _fixture.Send(new CancelDrivingBookingCommand(slot.Id, "Ill"), _fixture.Student, _start.AddHours(-2));
        _fixture.Choices.With(UserRole.Manager, Permission.ManageDrivingBookings, false);

        var result = await _fixture.Send(
            new ForgiveMissedLessonCommand(slot.Id, slot.Bookings[0].Id, "Because"), TestData.Manager(null), _start);

        result.Error.Should().Be(ApplicationErrors.Auth.PermissionNotGranted);
        _fixture.Contract.BurnedPracticeHours.Should().Be(2m);
    }

    [Fact]
    public async Task TypicalWeek_SavedAndOpened_OpensTheHorizonAndSkipsBusyTimeAndHolidays()
    {
        // Two weeks from Sunday the 1st of March 2026: the Tuesdays are the 3rd and the 10th; the 10th is a day off.
        _fixture.NonWorkingDays.Seed(
            NonWorkingDay.Create(new DateOnly(2026, 3, 10), null, "School holiday").Value);
        var week = Week(
            _fixture.Vehicle.Id,
            new WeeklyWindowItem(DayOfWeek.Tuesday, new TimeOnly(9, 0)),
            new WeeklyWindowItem(DayOfWeek.Wednesday, new TimeOnly(9, 0)));

        var result = await _fixture.Send(new SaveTypicalWeekCommand(week, OpenNow: true), _fixture.Instructor);

        result.IsSuccess.Should().BeTrue();
        _fixture.Weeks.Items.Should().ContainSingle();
        _fixture.Slots.Items.Should().OnlyContain(slot => slot.PlaceText == "At the school" && slot.Hours == 1.5m);
        _fixture.Slots.Items.Should().HaveCount(result.Value.ToOpen);
        result.Value.Skipped.Should().Contain(skipped => skipped.Reason == WindowSkipReason.DayOff);
    }

    [Fact]
    public async Task TypicalWeek_OpenedAgain_OpensNothingTwice()
    {
        var week = Week(_fixture.Vehicle.Id, new WeeklyWindowItem(DayOfWeek.Tuesday, new TimeOnly(9, 0)));
        await _fixture.Send(new SaveTypicalWeekCommand(week, OpenNow: true), _fixture.Instructor);
        var opened = _fixture.Slots.Items.Count;

        var result = await _fixture.Send(new SaveTypicalWeekCommand(week, OpenNow: true), _fixture.Instructor);

        opened.Should().BePositive();
        result.Value.ToOpen.Should().Be(0);
        result.Value.AlreadyOpen.Should().Be(opened);
        _fixture.Slots.Items.Should().HaveCount(opened);
    }

    [Fact]
    public async Task OpenSkills_ByTheOwnInstructor_ReplacesTheOpenSkills()
    {
        _fixture.SeedOwnInstructor(_fixture.Contract, InstructorId).OpenSkills([BuiltInListItems.CityDriving.Id]);

        var result = await _fixture.Send(
            new OpenSkillsCommand(_fixture.Contract.Id, [BuiltInListItems.VehicleControl.Id]), _fixture.Instructor);

        result.IsSuccess.Should().BeTrue();
        _fixture.Profiles.Items.Single().OpenSkillIds.Should().Equal(BuiltInListItems.VehicleControl.Id);
    }

    [Fact]
    public async Task OpenSkills_ByAStranger_ReturnsContractNotFound()
    {
        var result = await _fixture.Send(
            new OpenSkillsCommand(_fixture.Contract.Id, []), _fixture.SeedInstructor("stranger@example.com"));

        result.Error.Should().Be(ApplicationErrors.NotFound<Contract>());
    }

    [Fact]
    public async Task ContractPractice_ForTheStudent_CountsBurnedAndBookedHours()
    {
        _fixture.SeedOwnInstructor(_fixture.Contract, InstructorId);
        var missed = _fixture.SeedBookedSlot();
        await _fixture.Send(new CancelDrivingBookingCommand(missed.Id, "Ill"), _fixture.Student, _start.AddHours(-2));
        _fixture.SeedBookedSlot(_start.AddDays(1));

        var result = await _fixture.Send(new GetContractPracticeQuery(_fixture.Contract.Id), _fixture.Student);

        result.IsSuccess.Should().BeTrue();
        result.Value.Hours.Should().Be(new PracticeHoursItem(56m, 0m, 2m, 2m, 52m));
        result.Value.ActiveBookings.Should().Be(1);
        result.Value.OwnInstructor!.Id.Should().Be(InstructorId);
    }

    [Fact]
    public async Task UpdateRules_ServiceSoldByTheHour_IsRefused()
    {
        var service = AdditionalService.Create(
            "Extra hour", null, ServiceUnit.Hour, Money.Create(1500m, Currency.Create("RUB").Value).Value).Value;
        _fixture.Services.Seed(service);
        var rules = PracticeRulesDetails.From(PracticeRules.Default) with
        {
            MissedLesson = MissedLessonConsequence.ChargeService,
            MissedLessonServiceId = service.Id
        };

        var result = await _fixture.Send(new UpdatePracticeRulesCommand(rules), TestData.Administrator());

        result.Error.Should().Be(ApplicationErrors.DrivingPractice.MissedLessonServicePerHour);
    }
}
