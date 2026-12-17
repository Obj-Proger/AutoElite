using static AutoElite.Domain.Tests.Entities.ContractFixture35;

namespace AutoElite.Domain.Tests.Entities;

public class MoneyCatalogTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(10.555)]
    public void Discount_PercentOutOfRange_Fails(decimal percent)
    {
        Discount.Create("Student", null, DiscountKind.Percent, percent, null, DiscountScope.Course, null)
            .Error.Should().Be(DomainErrors.Discount.PercentOutOfRange);
    }

    [Fact]
    public void Discount_Amount_KeepsOnlyAmount()
    {
        var discount = Discount.Create("  Grant  ", "  For veterans ", DiscountKind.Amount, 15m, Of(5000m), DiscountScope.Everything, Today).Value;

        discount.Name.Should().Be("Grant");
        discount.Description.Should().Be("For veterans");
        discount.Percent.Should().BeNull();
        discount.Amount.Should().Be(Of(5000m));
    }

    [Fact]
    public void Discount_CanBeAppliedTo_ChecksHiddenExpiryAndCurrency()
    {
        var discount = Discount.Create("Grant", null, DiscountKind.Amount, null, Of(5000m), DiscountScope.Course, Today).Value;

        discount.CanBeAppliedTo(Rub, Today).IsSuccess.Should().BeTrue();
        discount.CanBeAppliedTo(Rub, Today.AddDays(1)).Error.Should().Be(DomainErrors.Discount.Expired);
        discount.CanBeAppliedTo(Usd, Today).Error.Should().Be(DomainErrors.Discount.CurrencyMismatch);
        discount.Hide();
        discount.CanBeAppliedTo(Rub, Today).Error.Should().Be(DomainErrors.Discount.Hidden);
    }

    [Fact]
    public void AdditionalService_PriceNotPositive_Fails()
    {
        AdditionalService.Create("Exam car", null, ServiceUnit.Exam, Of(0m)).Error.Should().Be(DomainErrors.AdditionalService.PriceNotPositive);
        AdditionalService.Create(" ", null, ServiceUnit.Exam, Of(100m)).Error.Should().Be(DomainErrors.AdditionalService.NameEmpty);
        AdditionalService.Create("Exam car", null, (ServiceUnit)9, Of(100m)).Error.Should().Be(DomainErrors.AdditionalService.UnitNotDefined);
    }

    [Fact]
    public void ScheduleTemplate_ThreeParts_PlansByShareAndOffset()
    {
        var template = PaymentScheduleTemplate.FromBuiltIn(BuiltInScheduleTemplates.ThreeParts);

        var plan = template.Plan(Of(60001m), Start, End);

        plan.Should().Equal(
            new PlannedInstallment(Start, Of(24000.40m)),
            new PlannedInstallment(Start.AddMonths(1), Of(18000.30m)),
            new PlannedInstallment(Start.AddMonths(2), Of(18000.30m)));
    }

    [Fact]
    public void ScheduleTemplate_PartsAfterEnd_AreMovedToEndAndMerged()
    {
        var template = PaymentScheduleTemplate.FromBuiltIn(BuiltInScheduleTemplates.ThreeParts);

        var plan = template.Plan(Of(60000m), Start, Start.AddDays(20));

        plan.Should().Equal(
            new PlannedInstallment(Start, Of(24000m)),
            new PlannedInstallment(Start.AddDays(20), Of(36000m)));
    }

    [Fact]
    public void ScheduleTemplate_Monthly_SplitsEquallyUpToEnd()
    {
        var template = PaymentScheduleTemplate.FromBuiltIn(BuiltInScheduleTemplates.Monthly);

        var plan = template.Plan(Of(60000m), Start, new DateOnly(2026, 4, 30));

        plan.Select(part => part.Amount.Amount).Should().Equal(20000m, 20000m, 20000m);
        plan.Select(part => part.DueDate).Should().Equal(Start, Start.AddMonths(1), Start.AddMonths(2));
    }

    [Fact]
    public void ScheduleTemplate_Reshape_ChecksShapes()
    {
        var template = PaymentScheduleTemplate.FromBuiltIn(BuiltInScheduleTemplates.Halves);
        var half = SchedulePart.Create(50m, 0, 0).Value;

        template.Reshape(ScheduleTemplateKind.Parts, [half]).Error.Should().Be(DomainErrors.PaymentScheduleTemplate.SharesNotWhole);
        template.Reshape(ScheduleTemplateKind.Parts, [half, half]).Error.Should().Be(DomainErrors.PaymentScheduleTemplate.PartsOutOfOrder);
        template.Reshape(ScheduleTemplateKind.Parts, []).Error.Should().Be(DomainErrors.PaymentScheduleTemplate.PartCountOutOfRange);
        SchedulePart.Create(0m, 0, 0).Error.Should().Be(DomainErrors.PaymentScheduleTemplate.ShareOutOfRange);
        SchedulePart.Create(10m, 61, 0).Error.Should().Be(DomainErrors.PaymentScheduleTemplate.OffsetOutOfRange);
    }

    [Fact]
    public void ScheduleTemplate_BuiltInRename_EmptyReturnsToTranslatedName()
    {
        var template = PaymentScheduleTemplate.FromBuiltIn(BuiltInScheduleTemplates.Halves);
        template.Rename("Two halves").IsSuccess.Should().BeTrue();

        template.Rename(" ").IsSuccess.Should().BeTrue();

        template.CustomName.Should().BeNull();
        template.Code.Should().NotBeNull();
        PaymentScheduleTemplate.Create(" ", ScheduleTemplateKind.Monthly, [], 5).Error.Should().Be(DomainErrors.PaymentScheduleTemplate.NameEmpty);
    }
}
