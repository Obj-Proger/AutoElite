namespace AutoElite.Domain.Tests.Entities;

/// <summary>A vehicle, contracts and windows for the tests of the driving practice.</summary>
internal static class PracticeFixture
{
    public static readonly DateTime Now = new(2026, 3, 2, 8, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime LessonStart = new(2026, 3, 5, 10, 0, 0, DateTimeKind.Utc);
    public static readonly Guid InstructorId = new("33333333-3333-3333-3333-333333333333");
    public static readonly Guid OtherInstructorId = new("44444444-4444-4444-4444-444444444444");
    public static readonly Guid ManagerId = new("55555555-5555-5555-5555-555555555555");
    public static readonly Currency Rub = Currency.Create("RUB").Value;

    public static readonly Vehicle Car = Vehicle.Register(
        LicensePlate.Create("А123ВС96").Value, "Lada", "Vesta", 2024, LicenseCategory.B, Transmission.Manual, null, Now).Value;

    public static readonly MissedLessonTerms Burning = new(MissedLessonConsequence.BurnHours, TimeSpan.FromHours(24));

    public static Contract Contract()
    {
        var student = User.Create(FullName.Create("Ivanov", "Ivan").Value, Email.Create("ivan@example.com").Value, null, null, Now).Value;
        var course = Course.Create("Category B", LicenseCategory.B, Money.Create(45000m, Rub).Value, 134, 56, null).Value;

        return Domain.Entities.Contract.Create(
            "AE-1", student, course, Money.Create(45000m, Rub).Value, Transmission.Manual, null, new(2026, 2, 1), new(2026, 5, 31), Now).Value;
    }

    public static AdditionalService Fee() =>
        AdditionalService.Create("Late cancellation", null, ServiceUnit.Once, Money.Create(800m, Rub).Value).Value;

    public static DrivingSlot Window(DateTime? start = null, double hours = 1.5)
    {
        var from = start ?? LessonStart;

        return DrivingSlot.Offer(
            InstructorId, Car, LessonPlace.Unknown, TimeInterval.Create(from, from.AddHours(hours)).Value, Now).Value;
    }

    public static DrivingSlot Booked(Contract contract)
    {
        var slot = Window();
        slot.Book(contract, Now);
        slot.ClearDomainEvents();

        return slot;
    }
}
