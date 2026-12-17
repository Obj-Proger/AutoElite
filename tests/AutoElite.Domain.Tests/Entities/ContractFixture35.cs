namespace AutoElite.Domain.Tests.Entities;

/// <summary>Shared builders for the tests of contract money, parties and refunds.</summary>
internal static class ContractFixture35
{
    public static readonly DateTime Now = new(2026, 2, 1, 10, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 2, 1);
    public static readonly DateOnly Start = new(2026, 2, 1);
    public static readonly DateOnly End = new(2026, 7, 31);
    public static readonly Guid ManagerId = new("33333333-3333-3333-3333-333333333333");
    public static readonly Currency Rub = Currency.Create("RUB").Value;
    public static readonly Currency Usd = Currency.Create("USD").Value;

    public static Money Of(decimal amount) => Money.Create(amount, Rub).Value;

    public static Course NewCourse(decimal price = 60000m, decimal? theoryPrice = null, int theoryHours = 134, int practiceHours = 56) =>
        Course.Create(
            "Category B", LicenseCategory.B, Of(price), theoryHours, practiceHours, null,
            theoryPrice is { } theory ? Of(theory) : null).Value;

    public static User NewStudent(DateOnly? birthDate = null)
    {
        var student = User.Create(FullName.Create("Ivanov", "Ivan").Value, Email.Create("ivan@example.com").Value, null, null, Now).Value;
        if (birthDate is { } date)
            student.SetBirthDate(date, Today);

        return student;
    }

    public static Contract NewContract(Course? course = null, decimal? price = null, User? student = null, ContractParties? parties = null)
    {
        course ??= NewCourse();

        return Contract.Create(
            "AE-1", student ?? NewStudent(), course, price is { } p ? Of(p) : course.Price, Transmission.Manual, null, Start, End, Now, parties).Value;
    }

    public static ContractPerson Parent(PersonRelation relation = PersonRelation.Mother) =>
        ContractPerson.Create(
            FullName.Create("Ivanova", "Elena").Value, relation, PhoneNumber.Create("+79001234567").Value, null, null, null).Value;

    public static Payment ConfirmedPayment(Contract contract, decimal amount, PaymentMethod method = PaymentMethod.Cash)
    {
        var payment = Payment.Register(contract, Of(amount), method, "Tuition", null, ManagerId, Now).Value;
        if (method == PaymentMethod.Online)
            payment.StartOnline(PaymentProvider.YooKassa, "2d4f-online", serviceSendsReceipt: true);

        payment.Confirm(contract, Now).IsSuccess.Should().BeTrue();

        return payment;
    }
}
