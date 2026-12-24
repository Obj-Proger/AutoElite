using static AutoElite.Domain.Tests.Entities.PracticeFixture;

namespace AutoElite.Domain.Tests.Entities;

public class DrivingSlotPracticeTests
{
    [Fact]
    public void CancelBooking_LateByStudent_BurnsHoursAndFreesSlot()
    {
        var contract = Contract();
        var slot = Booked(contract);
        var booking = slot.CurrentBooking!;

        var result = slot.CancelBooking(contract, contract.StudentId, "Ill", Burning, LessonStart.AddHours(-9));

        result.IsSuccess.Should().BeTrue();
        slot.Status.Should().Be(DrivingSlotStatus.Available);
        booking.IsLateCancellation.Should().BeTrue();
        booking.BurnedHours.Should().Be(1.5m);
        booking.HasConsequence.Should().BeTrue();
        contract.BurnedPracticeHours.Should().Be(1.5m);
        contract.CompletedPracticeHours.Should().Be(0m);
        slot.DomainEvents.OfType<DrivingLessonMissedDomainEvent>().Should().ContainSingle()
            .Which.Should().Match<DrivingLessonMissedDomainEvent>(missed => !missed.IsNoShow && missed.BurnedHours == 1.5m);
    }

    [Fact]
    public void CancelBooking_ByStudentInTime_CostsNothing()
    {
        var contract = Contract();
        var slot = Booked(contract);
        var booking = slot.CurrentBooking!;

        slot.CancelBooking(contract, contract.StudentId, "Plans changed", Burning, LessonStart.AddHours(-24));

        booking.IsLateCancellation.Should().BeFalse();
        booking.HasConsequence.Should().BeFalse();
        contract.BurnedPracticeHours.Should().Be(0m);
    }

    [Fact]
    public void CancelBooking_LateByStaff_CostsStudentNothing()
    {
        var contract = Contract();
        var slot = Booked(contract);

        slot.CancelBooking(contract, ManagerId, "Vehicle broke down", Burning, LessonStart.AddHours(-1));

        contract.BurnedPracticeHours.Should().Be(0m);
        slot.DomainEvents.OfType<DrivingLessonMissedDomainEvent>().Should().BeEmpty();
    }

    [Fact]
    public void CancelBooking_AnotherContract_ReturnsContractMismatchError()
    {
        var slot = Booked(Contract());

        slot.CancelBooking(Contract(), ManagerId, "Ill", Burning, Now).Error
            .Should().Be(DomainErrors.DrivingSlot.ContractMismatch);
    }

    [Fact]
    public void MarkNoShow_ChargingSchool_AddsProvidedServiceToContract()
    {
        var contract = Contract();
        var slot = Booked(contract);
        var terms = new MissedLessonTerms(MissedLessonConsequence.ChargeService, TimeSpan.FromHours(24), Fee());

        slot.MarkNoShow(contract, "See you next time", "Third time", terms, LessonStart.AddHours(1)).IsSuccess.Should().BeTrue();

        var line = contract.Services.Should().ContainSingle().Subject;
        line.IsProvided.Should().BeTrue();
        contract.Price.Amount.Should().Be(45800m);
        contract.BurnedPracticeHours.Should().Be(0m);
        slot.CurrentBooking!.ChargedServiceLineId.Should().Be(line.Id);
        slot.CurrentBooking!.InstructorNote.Should().Be("See you next time");
        slot.CurrentBooking!.ColleagueNote.Should().Be("Third time");
    }

    [Fact]
    public void MarkNoShow_ClosedContract_CostsNothing()
    {
        var contract = Contract();
        var slot = Booked(contract);
        contract.Terminate("Moved away", new(2026, 3, 5), Now);

        slot.MarkNoShow(contract, null, null, Burning, LessonStart.AddHours(1)).IsSuccess.Should().BeTrue();

        slot.CurrentBooking!.HasConsequence.Should().BeFalse();
        contract.BurnedPracticeHours.Should().Be(0m);
    }

    [Fact]
    public void ForgiveMissedLesson_BurnedHours_ReturnsThemOnce()
    {
        var contract = Contract();
        var slot = Booked(contract);
        var booking = slot.CurrentBooking!;
        slot.MarkNoShow(contract, null, null, Burning, LessonStart.AddHours(1));

        var result = slot.ForgiveMissedLesson(booking.Id, contract, ManagerId, "  Hospital note  ", LessonStart.AddDays(1));

        result.IsSuccess.Should().BeTrue();
        contract.BurnedPracticeHours.Should().Be(0m);
        booking.HasConsequence.Should().BeFalse();
        booking.ForgivenessReason.Should().Be("Hospital note");
        booking.BurnedHours.Should().Be(1.5m);
        slot.DomainEvents.OfType<MissedLessonForgivenDomainEvent>().Should().ContainSingle();
        slot.ForgiveMissedLesson(booking.Id, contract, ManagerId, "Again", LessonStart.AddDays(1)).Error
            .Should().Be(DomainErrors.DrivingSlot.NothingToForgive);
    }

    [Fact]
    public void ForgiveMissedLesson_ChargedService_TakesItOffContract()
    {
        var contract = Contract();
        var slot = Booked(contract);
        var booking = slot.CurrentBooking!;
        slot.MarkNoShow(
            contract, null, null, new(MissedLessonConsequence.ChargeService, TimeSpan.Zero, Fee()), LessonStart.AddHours(1));

        slot.ForgiveMissedLesson(booking.Id, contract, ManagerId, "Our mistake", LessonStart.AddDays(1)).IsSuccess.Should().BeTrue();

        contract.Services.Should().BeEmpty();
        contract.Price.Amount.Should().Be(45000m);
    }

    [Fact]
    public void ForgiveMissedLesson_WithoutReason_ReturnsReasonEmptyError()
    {
        var contract = Contract();
        var slot = Booked(contract);
        slot.MarkNoShow(contract, null, null, Burning, LessonStart.AddHours(1));

        slot.ForgiveMissedLesson(slot.CurrentBooking!.Id, contract, ManagerId, " ", LessonStart.AddDays(1)).Error
            .Should().Be(DomainErrors.DrivingSlot.ReasonEmpty);
        contract.BurnedPracticeHours.Should().Be(1.5m);
    }

    [Fact]
    public void Book_HeldWindow_OnlyByStudentItIsHeldFor()
    {
        var contract = Contract();
        var slot = Window();
        slot.HoldFor(contract.StudentId, Now.AddMinutes(30), Now).IsSuccess.Should().BeTrue();

        slot.Book(Contract(), Now.AddMinutes(10)).Error.Should().Be(DomainErrors.DrivingSlot.HeldForAnother);
        slot.Book(contract, Now.AddMinutes(10)).IsSuccess.Should().BeTrue();
        slot.HeldForStudentId.Should().BeNull();
    }

    [Fact]
    public void Book_AfterHoldEnded_ByAnyone()
    {
        var slot = Window();
        slot.HoldFor(Guid.NewGuid(), Now.AddMinutes(30), Now);

        slot.Book(Contract(), Now.AddMinutes(30)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Book_ByInstructor_KeepsWhoBookedAndComment()
    {
        var slot = Window();

        var booking = slot.Book(Contract(), Now, InstructorId, "  Parking before the exam ").Value;

        booking.BookedByUserId.Should().Be(InstructorId);
        booking.BookingComment.Should().Be("Parking before the exam");
    }

    [Fact]
    public void Move_BookedLesson_ChangesTimeAndInstructorAndTellsStudent()
    {
        var contract = Contract();
        var slot = Booked(contract);
        var start = LessonStart.AddDays(1);

        var result = slot.Move(OtherInstructorId, Car, TimeInterval.Create(start, start.AddHours(1.5)).Value, ManagerId, Now);

        result.IsSuccess.Should().BeTrue();
        slot.InstructorId.Should().Be(OtherInstructorId);
        slot.Time.StartUtc.Should().Be(start);
        slot.DomainEvents.Should().ContainSingle().Which.Should().Be(new DrivingLessonMovedDomainEvent(
            slot.Id, contract.StudentId, InstructorId, OtherInstructorId, LessonStart, start, ManagerId, Now));
    }

    [Fact]
    public void Move_BookedLessonToAnotherGearbox_ReturnsTransmissionMismatchError()
    {
        var slot = Booked(Contract());
        var automatic = Vehicle.Register(
            LicensePlate.Create("В456ОР96").Value, "Kia", "Rio", 2023, LicenseCategory.B, Transmission.Automatic, null, Now).Value;

        slot.Move(InstructorId, automatic, slot.Time, ManagerId, Now).Error
            .Should().Be(DomainErrors.DrivingSlot.TransmissionMismatch);
    }

    [Fact]
    public void Move_FreeWindow_RaisesNoEvent()
    {
        var slot = Window();
        var start = LessonStart.AddHours(3);

        slot.Move(InstructorId, Car, TimeInterval.Create(start, start.AddHours(1)).Value, InstructorId, Now).IsSuccess
            .Should().BeTrue();
        slot.DomainEvents.Should().BeEmpty();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10_000_000)]
    public void Complete_OdometerOutOfRange_ReturnsError(int odometer)
    {
        var contract = Contract();
        var slot = Booked(contract);

        slot.Complete(contract, new LessonOutcome(1.5m, [], OdometerKm: odometer), 10, LessonStart.AddHours(2)).Error
            .Should().Be(DomainErrors.DrivingSlot.OdometerOutOfRange);
    }

    [Fact]
    public void LessonPlace_InactivePlace_ReturnsPlaceInactiveError()
    {
        var place = Place.Create("Old", PlaceKind.MeetingPoint, Address.Create("Moscow", "Mira 4").Value, null, null, null).Value;
        place.Deactivate();

        LessonPlace.Create(place, null).Error.Should().Be(DomainErrors.DrivingSlot.PlaceInactive);
    }

    [Fact]
    public void LessonPlace_CataloguePlaceAndText_KeepsPlaceOnly()
    {
        var place = Place.Create("Taganskaya", PlaceKind.MeetingPoint, Address.Create("Moscow", "Taganskaya 1").Value, null, null, null).Value;

        LessonPlace.Create(place, "somewhere").Value.Should().Be(new LessonPlace(place.Id, null));
    }

    [Fact]
    public void Place_MapLinkThatIsNotWebAddress_ReturnsError()
    {
        Place.Create("X", PlaceKind.MeetingPoint, Address.Create("Moscow", "Mira 4").Value, "javascript:alert(1)", null, null).Error
            .Should().Be(DomainErrors.Place.MapLinkNotValid);
    }
}
