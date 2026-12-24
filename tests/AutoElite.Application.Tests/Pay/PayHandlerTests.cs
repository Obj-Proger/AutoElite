using AutoElite.Application.Analytics;
using AutoElite.Application.Common;
using AutoElite.Application.Pay;
using AutoElite.Application.Staff;
using AutoElite.Application.Tests.DrivingSlots;
using AutoElite.Application.Users;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Application.Tests.Pay;

public class PayHandlerTests
{
    // Today is 1 March, so January and February are over.
    private static readonly DateOnly _january = new(2026, 1, 1);
    private static readonly DateOnly _february = new(2026, 2, 1);
    private static readonly PayTerms _terms = new(700, null, 50, null);

    private readonly DrivingSlotFixture _school = new();
    private readonly FakeCurrentUser _administrator;

    public PayHandlerTests()
    {
        var user = TestData.NewUser("administrator@example.com");
        _school.Users.Seed(user);
        _school.Roles.Seed(user.Id, UserRole.Administrator);
        _administrator = new FakeCurrentUser { UserId = user.Id, Roles = new HashSet<UserRole> { UserRole.Administrator } };
        _school.StaffQueries.Rows.Add(new StaffRow(
            new UserListItem(
                InstructorId, "Ivanov", "Ivan", null, "ivan@example.com", null, null, null, null, true, true,
                [UserRole.DrivingInstructor]),
            [], [], 0, []));
    }

    private Guid InstructorId => _school.Instructor.UserId!.Value;

    private void SeedWork(DateOnly month, int day, decimal hours, PayLineKind kind = PayLineKind.Driving) =>
        _school.Pay.Work.Add(new WorkRow(
            InstructorId, kind, month.AddDays(day - 1).ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc), hours, "Student"));

    private Task<Result> SetRate(DateOnly from, PayTerms? terms = null) =>
        _school.Send(new SetPayRateCommand(InstructorId, from, terms ?? _terms), _administrator);

    private Task<Result> Close(DateOnly month, bool withUnmarked = false) =>
        _school.Send(new ClosePayMonthCommand(month, withUnmarked), _administrator);

    private async Task<PaySheet> SheetAsync(DateOnly month) =>
        (await _school.Send(new GetPayMonthQuery(month), _administrator)).Value.Staff.Should().ContainSingle().Which;

    private void Rules(Func<StaffRules, StaffRules> change)
    {
        _school.Rules(rules => rules);
        _school.Settings.Settings!.UpdateStaffRules(change(StaffRules.Default)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Month_MultipliesTheHoursByTheRatesAndAddsTheAdjustments()
    {
        await SetRate(_january);
        SeedWork(_february, 3, 4);
        SeedWork(_february, 4, 2, PayLineKind.Burnt);
        await _school.Send(new AddPayAdjustmentCommand(InstructorId, _february.AddDays(9), 1_000, "Saturday"), _administrator);
        _school.Pay.Unmarked[InstructorId] = 2;

        var month = (await _school.Send(new GetPayMonthQuery(_february.AddDays(5)), _administrator)).Value;

        var sheet = month.Staff.Should().ContainSingle().Which;
        sheet.DrivingHours.Should().Be(4);
        sheet.BurntHours.Should().Be(2);
        sheet.Total.Should().Be(2_800 + 700 + 1_000);
        sheet.UnmarkedLessons.Should().Be(2);
        month.MayClose.Should().BeTrue();
    }

    [Fact]
    public async Task Close_FreezesTheMonthAndMovesTheDifferenceToTheNext()
    {
        await SetRate(_january);
        SeedWork(_january, 12, 2);
        (await Close(_january)).IsSuccess.Should().BeTrue();

        SeedWork(_january, 13, 1);
        SeedWork(_february, 3, 1);

        (await SheetAsync(_january)).Total.Should().Be(1_400);
        var february = await SheetAsync(_february);
        february.Total.Should().Be(1_400);
        february.DrivingHours.Should().Be(1);
        february.Lines.Should().ContainSingle(line => line.Kind == PayLineKind.Correction)
            .Which.ForMonth.Should().Be(_january);

        (await Close(_february)).IsSuccess.Should().BeTrue();
        (await SheetAsync(new DateOnly(2026, 3, 1))).Total.Should().Be(0);
    }

    [Fact]
    public async Task ClosedMonth_RefusesRatesAndAdjustments()
    {
        await SetRate(_january);
        var rateId = _school.PayRates.Items.Single().Id;
        await Close(_january);

        (await SetRate(_january.AddDays(20))).Error.Should().Be(ApplicationErrors.Pay.MonthClosed);
        (await _school.Send(new DeletePayRateCommand(rateId), _administrator)).Error.Should().Be(ApplicationErrors.Pay.MonthClosed);
        (await _school.Send(new AddPayAdjustmentCommand(InstructorId, _january, 1, "Bonus"), _administrator)).Error
            .Should().Be(ApplicationErrors.Pay.MonthClosed);
        (await Close(_january)).Error.Should().Be(ApplicationErrors.Pay.MonthClosed);
        (await SetRate(_february)).IsSuccess.Should().BeTrue();
        (await _school.Send(new GetPayRatesQuery(InstructorId), _administrator)).Value
            .Select(rate => rate.MayDelete).Should().Equal(true, false);
    }

    [Fact]
    public async Task Close_WithUnmarkedLessons_NeedsAConfirmation()
    {
        _school.Pay.Unmarked[InstructorId] = 1;

        (await Close(_february)).Error.Should().Be(ApplicationErrors.Pay.UnmarkedLessons);
        (await Close(_february, withUnmarked: true)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Close_OutOfOrder_Fails()
    {
        await Close(new DateOnly(2025, 12, 1));

        (await Close(_february)).Error.Should().Be(ApplicationErrors.Pay.NotNextMonth);
        (await Close(new DateOnly(2026, 3, 1))).Error.Should().Be(ApplicationErrors.Pay.NotNextMonth);
    }

    [Fact]
    public async Task SetRate_OnTheSameDay_ChangesIt()
    {
        await SetRate(_february);
        await SetRate(_february, _terms with { DrivingHour = 900 });

        _school.PayRates.Items.Should().ContainSingle().Which.DrivingHour.Should().Be(900);
    }

    [Fact]
    public async Task MyPay_FollowsWhatTheSchoolShows()
    {
        await SetRate(_january);
        SeedWork(_february, 3, 2);
        GetMyPayQuery mine = new(_february);

        (await _school.Send(mine, _school.Instructor)).Value.Sheet.Total.Should().Be(1_400);

        Rules(rules => rules with { StaffSeePay = false });
        var hours = (await _school.Send(mine, _school.Instructor)).Value.Sheet;
        hours.DrivingHours.Should().Be(2);
        hours.Total.Should().BeNull();
        hours.Lines.Should().BeEmpty();

        Rules(rules => rules with { StaffSeeHours = false });
        (await _school.Send(mine, _school.Instructor)).Error.Should().Be(ApplicationErrors.Pay.Hidden);
        (await _school.Send(new GetPayWorkQuery(_february), _school.Instructor)).Error.Should().Be(ApplicationErrors.Pay.Hidden);
    }

    [Fact]
    public async Task Work_OfSomeoneElse_IsForTheAdministratorOnly()
    {
        SeedWork(_february, 3, 2);

        (await _school.Send(new GetPayWorkQuery(_february, _administrator.UserId), _school.Instructor)).Error
            .Should().Be(ApplicationErrors.Auth.Forbidden);
        (await _school.Send(new GetPayWorkQuery(_february, InstructorId), _administrator)).Value
            .Lessons.Should().ContainSingle();
    }

    [Fact]
    public async Task HoursOnly_LeavesTheAmountsOutAndCannotBeClosed()
    {
        await SetRate(_january);
        SeedWork(_february, 3, 2);
        Rules(rules => rules with { CountsPay = false });

        (await SheetAsync(_february)).Total.Should().BeNull();
        (await Close(_february)).Error.Should().Be(ApplicationErrors.Pay.PayNotCounted);
    }

    [Fact]
    public async Task Export_LaysOutARowForEveryoneAndTheSum()
    {
        await SetRate(_january);
        SeedWork(_february, 3, 2);

        var file = (await _school.Send(new ExportPayQuery(_february, ReportFormat.Excel), _administrator)).Value;

        file.FileName.Should().Be("pay-2026-02.xlsx");
        var table = _school.Reports.LastDocument!.Tables.Should().ContainSingle().Which;
        table.Rows.Should().HaveCount(2);
        table.Rows[1][^1].Should().Be(1_400m);
        table.Rows.Should().OnlyContain(row => row.Count == table.Columns.Count);
    }
}
