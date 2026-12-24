namespace AutoElite.Domain.Tests.Policies;

public class PayCalculatorTests
{
    private static readonly DateOnly _january = new(2027, 1, 1);
    private static readonly Guid _user = Guid.CreateVersion7();

    private static PayRate Rate(DateOnly from, decimal? driving = 700, decimal? theory = null, decimal? salary = null) =>
        PayRate.Set(_user, from, new PayTerms(driving, theory, 50, salary)).Value;

    private static PaidWork Work(int day, decimal hours, PayLineKind kind = PayLineKind.Driving) =>
        new(kind, _january.AddDays(day - 1), hours);

    [Fact]
    public void ForWork_ExamsArePaidByTheirOwnRate()
    {
        var rate = PayRate.Set(_user, _january, new PayTerms(700, null, 50, null, 500)).Value;

        PayCalculator.ForWork(_january, [new PaidWork(PayLineKind.Exam, _january.AddDays(3), 1.5m)], [rate])
            .Should().Equal(new PayLine(PayLineKind.Exam, 1.5m, 500, 750, null, null));
    }

    [Fact]
    public void ForWork_SumsTheHoursByKind()
    {
        var lines = PayCalculator.ForWork(
            _january,
            [Work(5, 1.5m), Work(6, 2), Work(7, 3, PayLineKind.Burnt), Work(8, 2, PayLineKind.Theory), Work(40, 10)],
            [Rate(_january, theory: 600)]);

        lines.Should().Equal(
            new PayLine(PayLineKind.Driving, 3.5m, 700, 2_450, null, null),
            new PayLine(PayLineKind.Theory, 2, 600, 1_200, null, null),
            new PayLine(PayLineKind.Burnt, 3, 350, 1_050, null, null));
    }

    [Fact]
    public void ForWork_RateChangedWithinTheMonth_KeepsTheHoursApart()
    {
        var lines = PayCalculator.ForWork(
            _january, [Work(14, 2), Work(15, 2)], [Rate(_january), Rate(_january.AddDays(14), 800)]);

        lines.Select(line => (line.Rate, line.Amount)).Should().Equal((700m, 1_400m), (800m, 1_600m));
    }

    [Fact]
    public void ForWork_WithoutARate_CountsTheHoursAndPaysNothing()
    {
        var line = PayCalculator.ForWork(_january, [Work(5, 2)], []).Should().ContainSingle().Which;

        line.Hours.Should().Be(2);
        line.Rate.Should().BeNull();
        line.Amount.Should().Be(0);
    }

    [Fact]
    public void ForWork_SalaryFromTheMiddleOfTheMonth_IsPaidForItsDays()
    {
        PayCalculator.ForWork(_january, [], [Rate(_january.AddDays(-40), null, null, 31_000)])
            .Should().ContainSingle().Which.Amount.Should().Be(31_000);
        PayCalculator.ForWork(_january, [], [Rate(_january.AddDays(21), null, null, 31_000)])
            .Should().ContainSingle().Which.Amount.Should().Be(10_000);
    }

    [Fact]
    public void Correction_CountsWhatWasPaidAndCorrectedAlready()
    {
        PayLine[] closed =
        [
            new(PayLineKind.Driving, 2, 700, 1_400, null, null), new(PayLineKind.Adjustment, null, null, 500, null, "Saturday")
        ];
        var now = PayCalculator.ForWork(_january, [Work(5, 4)], [Rate(_january)]);

        var correction = PayCalculator.Correction(_january, now, closed, [])!;
        var after = PayCalculator.Correction(_january, now, closed, [correction]);

        correction.Should().Be(new PayLine(PayLineKind.Correction, null, null, 1_400, _january, null));
        after.Should().BeNull();
    }

    [Fact]
    public void Close_BeforeTheMonthIsOver_Fails()
    {
        var lines = new Dictionary<Guid, IReadOnlyList<PayLine>> { [_user] = [] };
        var rouble = Currency.Create("RUB").Value;

        PayPeriod.Close(_january, new DateOnly(2027, 1, 31), lines, rouble, _user, DateTime.UtcNow)
            .Error.Should().Be(DomainErrors.Pay.MonthNotOver);
        PayPeriod.Close(_january.AddDays(9), new DateOnly(2027, 2, 1), lines, rouble, _user, DateTime.UtcNow)
            .Value.Month.Should().Be(_january);
    }

    [Theory]
    [InlineData(-1, 50)]
    [InlineData(700, 101)]
    [InlineData(0.001, 50)]
    public void SetRate_OutOfRange_Fails(double driving, int burntPercent) =>
        PayRate.Set(_user, _january, new PayTerms((decimal)driving, null, burntPercent, null))
            .Error.Should().Be(DomainErrors.Pay.RateOutOfRange);

    [Fact]
    public void Adjustment_NeedsAnAmountAndAReason()
    {
        PayAdjustment.Enter(_user, _january, 0, "Bonus", _user).Error.Should().Be(DomainErrors.Pay.AdjustmentOutOfRange);
        PayAdjustment.Enter(_user, _january, -500, " ", _user).Error.Should().Be(DomainErrors.Pay.ReasonRequired);
        PayAdjustment.Enter(_user, _january.AddDays(20), -500, "Fine", _user).Value.Month.Should().Be(_january);
    }
}
