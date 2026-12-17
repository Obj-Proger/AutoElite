using static AutoElite.Domain.Tests.Entities.ContractFixture35;

namespace AutoElite.Domain.Tests.Entities;

public class ContractMoneyTests
{
    private static Discount PercentDiscount(decimal percent, DiscountScope scope = DiscountScope.Course) =>
        Discount.Create("Student", null, DiscountKind.Percent, percent, null, scope, null).Value;

    private static AdditionalService Service(decimal price = 2500m) =>
        AdditionalService.Create("Extra driving hour", null, ServiceUnit.Hour, Of(price)).Value;

    [Fact]
    public void Create_StartsWithCoursePriceNoDiscountAndNoSchedule()
    {
        var contract = NewContract(price: 58000m);

        contract.CoursePrice.Should().Be(Of(58000m));
        contract.Price.Should().Be(Of(58000m));
        contract.DiscountAmount.Should().Be(Of(0m));
        contract.Services.Should().BeEmpty();
        contract.Installments.Should().BeEmpty();
    }

    [Fact]
    public void ApplyDiscount_Percent_ReducesCoursePriceAndRounds()
    {
        var contract = NewContract(price: 60001m);

        var result = contract.ApplyDiscount(ContractDiscount.Of(PercentDiscount(10m)));

        result.IsSuccess.Should().BeTrue();
        contract.DiscountAmount.Should().Be(Of(6000.10m));
        contract.Price.Should().Be(Of(54000.90m));
    }

    [Fact]
    public void ApplyDiscount_ToEverything_ReducesServicesToo()
    {
        var contract = NewContract(price: 60000m);
        contract.AddService(Service(10000m), 1, Now);

        contract.ApplyDiscount(ContractDiscount.Of(PercentDiscount(10m, DiscountScope.Everything)));

        contract.DiscountAmount.Should().Be(Of(7000m));
        contract.Price.Should().Be(Of(63000m));
    }

    [Fact]
    public void ApplyDiscount_AmountAboveCoursePrice_IsCappedAndLeavesNothing()
    {
        var contract = NewContract(price: 60000m);
        var discount = Discount.Create("Grant", null, DiscountKind.Amount, null, Of(70000m), DiscountScope.Course, null).Value;

        var result = contract.ApplyDiscount(ContractDiscount.Of(discount));

        result.Error.Should().Be(DomainErrors.Contract.DiscountLeavesNothing);
        contract.Price.Should().Be(Of(60000m));
    }

    [Fact]
    public void ApplyDiscount_Null_TakesDiscountOff()
    {
        var contract = NewContract(price: 60000m);
        contract.ApplyDiscount(ContractDiscount.Of(PercentDiscount(5m)));

        contract.ApplyDiscount(null);

        contract.Discount.Should().BeNull();
        contract.Price.Should().Be(Of(60000m));
    }

    [Fact]
    public void AddService_AddsLineAndRaisesPrice()
    {
        var contract = NewContract(price: 60000m);

        var result = contract.AddService(Service(), 4, Now);

        result.IsSuccess.Should().BeTrue();
        result.Value.Total.Should().Be(Of(10000m));
        contract.ServicesTotal.Should().Be(Of(10000m));
        contract.Price.Should().Be(Of(70000m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    public void AddService_QuantityOutOfRange_Fails(int quantity)
    {
        var contract = NewContract();

        contract.AddService(Service(), quantity, Now).Error.Should().Be(DomainErrors.Contract.ServiceQuantityOutOfRange);
    }

    [Fact]
    public void AddService_Hidden_Fails()
    {
        var contract = NewContract();
        var service = Service();
        service.Hide();

        contract.AddService(service, 1, Now).Error.Should().Be(DomainErrors.AdditionalService.Hidden);
    }

    [Fact]
    public void RemoveService_Provided_FailsAndOtherwiseLowersPrice()
    {
        var contract = NewContract(price: 60000m);
        var provided = contract.AddService(Service(), 1, Now).Value;
        var planned = contract.AddService(Service(), 2, Now).Value;
        contract.MarkServiceProvided(provided.Id, true);

        contract.RemoveService(provided.Id).Error.Should().Be(DomainErrors.Contract.ServiceProvided);
        contract.RemoveService(planned.Id).IsSuccess.Should().BeTrue();

        contract.Price.Should().Be(Of(62500m));
        contract.RemoveService(Guid.NewGuid()).Error.Should().Be(DomainErrors.Contract.ServiceNotFound);
    }

    [Fact]
    public void SetSchedule_ValidParts_ReplacesSchedule()
    {
        var contract = NewContract(price: 60000m);

        var result = contract.SetSchedule(
            [new(Start, Of(24000m)), new(Start.AddMonths(1), Of(18000m)), new(Start.AddMonths(2), Of(18000m))]);

        result.IsSuccess.Should().BeTrue();
        contract.Installments.Select(part => part.Number).Should().Equal(1, 2, 3);
    }

    [Fact]
    public void SetSchedule_InvalidParts_Fails()
    {
        var contract = NewContract(price: 60000m);

        contract.SetSchedule([]).Error.Should().Be(DomainErrors.Contract.SchedulePartCountOutOfRange);
        contract.SetSchedule([new(Start, Of(30000m)), new(Start, Of(30000m))]).Error.Should().Be(DomainErrors.Contract.ScheduleOutOfOrder);
        contract.SetSchedule([new(End.AddDays(1), Of(60000m))]).Error.Should().Be(DomainErrors.Contract.ScheduleAfterEnd);
        contract.SetSchedule([new(Start, Of(59999m))]).Error.Should().Be(DomainErrors.Contract.ScheduleNotPrice);
        contract.SetSchedule([new(Start, Money.Create(60000m, Usd).Value)]).Error.Should().Be(DomainErrors.Contract.CurrencyMismatch);
    }

    [Fact]
    public void ScheduleOn_CoversPartsInOrderAndMarksOverdue()
    {
        var contract = NewContract(price: 60000m);
        contract.SetSchedule([new(Start, Of(24000m)), new(Start.AddMonths(1), Of(18000m)), new(Start.AddMonths(2), Of(18000m))]);
        contract.ApplyPayment(Of(30000m));

        var states = contract.ScheduleOn(Start.AddMonths(1).AddDays(5));

        states[0].IsPaid.Should().BeTrue();
        states[1].Paid.Should().Be(Of(6000m));
        states[1].Remaining.Should().Be(Of(12000m));
        states[1].DaysOverdue.Should().Be(5);
        states[2].IsOverdue.Should().BeFalse();
    }

    [Fact]
    public void PriceGoesUp_AddsDifferenceToLastPart()
    {
        var contract = NewContract(price: 60000m);
        contract.SetSchedule([new(Start, Of(30000m)), new(Start.AddMonths(1), Of(30000m))]);

        contract.AddService(Service(), 2, Now);

        contract.Installments.Select(part => part.Amount).Should().Equal(Of(30000m), Of(35000m));
    }

    [Fact]
    public void PriceGoesDown_TakesDifferenceFromLastPartsAndDropsEmptyOnes()
    {
        var contract = NewContract(price: 60000m);
        contract.SetSchedule([new(Start, Of(40000m)), new(Start.AddMonths(1), Of(10000m)), new(Start.AddMonths(2), Of(10000m))]);

        contract.ApplyDiscount(ContractDiscount.Of(Discount.Create("Grant", null, DiscountKind.Amount, null, Of(15000m), DiscountScope.Course, null).Value));

        contract.Installments.Select(part => part.Amount).Should().Equal(Of(40000m), Of(5000m));
        contract.Installments.Sum(part => part.Amount.Amount).Should().Be(contract.Price.Amount);
    }

    [Fact]
    public void ChangePrice_ChangesCoursePriceKeepingDiscountAndServices()
    {
        var contract = NewContract(price: 60000m);
        contract.ApplyDiscount(ContractDiscount.Of(PercentDiscount(10m)));
        contract.AddService(Service(), 1, Now);

        contract.ChangePrice(Of(50000m)).IsSuccess.Should().BeTrue();

        contract.CoursePrice.Should().Be(Of(50000m));
        contract.Price.Should().Be(Of(47500m));
    }

    [Fact]
    public void TheoryShare_ComesFromTheoryPriceOrHours()
    {
        NewContract(NewCourse(60000m, theoryPrice: 18000m)).TheoryShare.Should().Be(0.3m);
        NewContract(NewCourse(60000m, theoryHours: 100, practiceHours: 60)).TheoryShare.Should().Be(0.625m);
    }

    [Fact]
    public void RecordReminder_UnknownPart_Fails()
    {
        var contract = NewContract(price: 60000m);
        contract.SetSchedule([new(Start, Of(60000m))]);

        contract.RecordReminder(Guid.NewGuid(), Today).Error.Should().Be(DomainErrors.Contract.InstallmentNotFound);
        contract.RecordReminder(contract.Installments[0].Id, Today).IsSuccess.Should().BeTrue();
        contract.Installments[0].RemindedOn.Should().Be(Today);
    }
}
