using System.Globalization;
using static AutoElite.Domain.Tests.Entities.PracticeFixture;

namespace AutoElite.Domain.Tests.Entities;

public class WaitingListEntryTests
{
    private static readonly DateOnly _today = new(2026, 3, 2);

    private static readonly WaitingListWish _wish = new(
        InstructorId, [DayOfWeek.Monday, DayOfWeek.Thursday], new(10, 0), new(14, 0), new(2026, 3, 31));

    private static WaitingListEntry Entry(Contract? contract = null) =>
        WaitingListEntry.Join(contract ?? Contract(), _wish, _today, Now).Value;

    [Theory]
    [InlineData("2026-03-05T10:00", "2026-03-05T11:30", true)] // Thursday
    [InlineData("2026-03-05T12:30", "2026-03-05T14:00", true)]
    [InlineData("2026-03-05T13:00", "2026-03-05T14:30", false)]
    [InlineData("2026-03-05T09:30", "2026-03-05T11:00", false)]
    [InlineData("2026-03-06T10:00", "2026-03-06T11:30", false)] // Friday
    [InlineData("2026-04-02T10:00", "2026-04-02T11:30", false)] // after the last day
    public void Suits_ChecksDayTimeAndLastDay(string start, string end, bool expected)
    {
        Entry().Suits(InstructorId, DateTime.Parse(start, CultureInfo.InvariantCulture), DateTime.Parse(end, CultureInfo.InvariantCulture))
            .Should().Be(expected);
    }

    [Fact]
    public void Suits_AnotherInstructor_OnlyWhenAnyIsWanted()
    {
        var entry = Entry();
        var start = new DateTime(2026, 3, 5, 10, 0, 0);
        entry.Suits(OtherInstructorId, start, start.AddHours(1)).Should().BeFalse();

        entry.Change(_wish with { InstructorId = null }, _today);

        entry.Suits(OtherInstructorId, start, start.AddHours(1)).Should().BeTrue();
    }

    [Fact]
    public void Skip_LeavesTheWindowOutOfTheOffers()
    {
        var entry = Entry();
        var slotId = Guid.CreateVersion7();
        entry.WasOffered(slotId).Should().BeFalse();

        entry.Skip(slotId);
        entry.Skip(slotId);

        entry.WasOffered(slotId).Should().BeTrue();
        entry.OfferedSlotId.Should().BeNull();
    }

    [Fact]
    public void Offer_HoldsWindowAndRaisesEvent()
    {
        var contract = Contract();
        var entry = Entry(contract);
        var slot = Window();

        entry.Offer(slot, Now.AddMinutes(30), Now).IsSuccess.Should().BeTrue();

        slot.HeldForStudentId.Should().Be(contract.StudentId);
        slot.IsHeldAt(Now.AddMinutes(29)).Should().BeTrue();
        slot.IsHeldAt(Now.AddMinutes(30)).Should().BeFalse();
        entry.OfferedSlotId.Should().Be(slot.Id);
        entry.DomainEvents.OfType<DrivingWindowOfferedDomainEvent>().Should().ContainSingle()
            .Which.HeldUntilUtc.Should().Be(Now.AddMinutes(30));
    }

    [Fact]
    public void Offer_WhileThinkingAboutAnother_Fails()
    {
        var entry = Entry();
        entry.Offer(Window(), Now.AddMinutes(30), Now);
        var other = Window(LessonStart.AddDays(1));

        entry.Offer(other, Now.AddMinutes(30), Now).Error.Should().Be(DomainErrors.WaitingList.NotWaiting);
        other.HeldForStudentId.Should().BeNull();
    }

    [Fact]
    public void PassOffer_DoesNotOfferSameWindowAgain()
    {
        var entry = Entry();
        var slot = Window();
        entry.Offer(slot, Now.AddMinutes(30), Now);

        entry.PassOffer().IsSuccess.Should().BeTrue();

        entry.WasOffered(slot.Id).Should().BeTrue();
        entry.OfferedSlotId.Should().BeNull();
        entry.Status.Should().Be(WaitingListStatus.Waiting);
        entry.PassOffer().Error.Should().Be(DomainErrors.WaitingList.NoOffer);
    }

    [Fact]
    public void Announce_TellsOnceWithoutHolding()
    {
        var entry = Entry();
        var slot = Window();

        entry.Announce(slot, Now);
        entry.Announce(slot, Now);

        slot.HeldForStudentId.Should().BeNull();
        entry.DomainEvents.OfType<DrivingWindowOfferedDomainEvent>().Should().ContainSingle().Which.HeldUntilUtc.Should().BeNull();
    }

    [Fact]
    public void Leave_Twice_ReturnsNotWaitingError()
    {
        var entry = Entry();
        entry.Leave().IsSuccess.Should().BeTrue();

        entry.Status.Should().Be(WaitingListStatus.Left);
        entry.Leave().Error.Should().Be(DomainErrors.WaitingList.NotWaiting);
    }

    [Fact]
    public void Join_NotValidWish_ReturnsMatchingError()
    {
        WaitingListEntry.Join(Contract(), _wish with { Days = [] }, _today, Now).Error.Should().Be(DomainErrors.WaitingList.DaysEmpty);
        WaitingListEntry.Join(Contract(), _wish with { ToTime = _wish.FromTime }, _today, Now).Error
            .Should().Be(DomainErrors.WaitingList.TimeNotValid);
        WaitingListEntry.Join(Contract(), _wish with { UntilDate = _today.AddDays(-1) }, _today, Now).Error
            .Should().Be(DomainErrors.WaitingList.UntilDateOutOfRange);
        WaitingListEntry.Join(Contract(), _wish with { UntilDate = _today.AddDays(91) }, _today, Now).Error
            .Should().Be(DomainErrors.WaitingList.UntilDateOutOfRange);
    }
}
