using System.Globalization;
using AutoElite.Application.AccessLog;
using AutoElite.Application.Analytics;
using AutoElite.Application.Common.Localization;
using AutoElite.Application.Settings;
using AutoElite.Application.Staff;
using AutoElite.Application.Users;

namespace AutoElite.Application.Pay;

/// <summary>The hours and the pay of a staff member for a month.</summary>
/// <param name="UserId">The staff member.</param>
/// <param name="Name">The full name.</param>
/// <param name="PhotoDocumentId">The photo, if any.</param>
/// <param name="Roles">The roles.</param>
/// <param name="DrivingHours">The hours of driving.</param>
/// <param name="TheoryHours">The academic hours of theory.</param>
/// <param name="BurntHours">The hours written off for late cancellations and no-shows.</param>
/// <param name="ExamHours">The hours of internal exams.</param>
/// <param name="Total">The pay; empty when the school counts only the hours or does not show the pay to the caller.</param>
/// <param name="Lines">The lines of the pay; empty along with the pay.</param>
/// <param name="LacksRate">Whether some of the work has no rate, so it is not paid.</param>
/// <param name="UnmarkedLessons">How many lessons and exams that are over are not marked, so their hours are not counted.</param>
public sealed record PaySheet(
    Guid UserId,
    string Name,
    Guid? PhotoDocumentId,
    IReadOnlyList<UserRole> Roles,
    decimal DrivingHours,
    decimal TheoryHours,
    decimal BurntHours,
    decimal ExamHours,
    decimal? Total,
    IReadOnlyList<PayLine> Lines,
    bool LacksRate,
    int UnmarkedLessons);

/// <summary>The hours and the pay of the staff for a month.</summary>
/// <param name="Month">The first day of the month.</param>
/// <param name="ClosedAtUtc">When the month was closed, or <see langword="null"/> while it is open.</param>
/// <param name="MayClose">Whether the month may be closed now.</param>
/// <param name="Currency">The code of the currency.</param>
/// <param name="CountsPay">Whether the school works out the pay, or only the hours.</param>
/// <param name="Staff">The staff, sorted by name.</param>
public sealed record PayMonthDetails(
    DateOnly Month, DateTime? ClosedAtUtc, bool MayClose, string Currency, bool CountsPay, IReadOnlyList<PaySheet> Staff);

/// <summary>A rate of a staff member.</summary>
/// <param name="Id">The rate.</param>
/// <param name="StartsOn">The first day.</param>
/// <param name="Terms">The rates.</param>
/// <param name="MayDelete">Whether its month is open, so it can be deleted or changed.</param>
public sealed record PayRateItem(Guid Id, DateOnly StartsOn, PayTerms Terms, bool MayDelete);

/// <summary>An addition or a deduction of an open month.</summary>
/// <param name="Id">The adjustment.</param>
/// <param name="Amount">The amount; a deduction is below zero.</param>
/// <param name="Reason">The reason.</param>
public sealed record PayAdjustmentItem(Guid Id, decimal Amount, string Reason);

/// <summary>What the pay of a staff member is made of.</summary>
/// <param name="Lessons">The lessons that count, the earliest first.</param>
/// <param name="Adjustments">The additions and deductions while the month is open; a closed one keeps them in its lines.</param>
public sealed record PayWork(IReadOnlyList<WorkRow> Lessons, IReadOnlyList<PayAdjustmentItem> Adjustments);

/// <summary>Reads the hours and the pay of the staff for a month.</summary>
/// <param name="Month">Any day of the month.</param>
/// <param name="BranchId">Only staff of this branch.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record GetPayMonthQuery(DateOnly Month, Guid? BranchId = null) : IQuery<PayMonthDetails>;

/// <summary>Handles <see cref="GetPayMonthQuery"/>.</summary>
internal sealed class GetPayMonthQueryHandler(PaySheets sheets) : IQueryHandler<GetPayMonthQuery, PayMonthDetails>
{
    /// <inheritdoc />
    public async Task<Result<PayMonthDetails>> Handle(GetPayMonthQuery query, CancellationToken cancellationToken) =>
        await sheets.GetAsync(PayRoll.MonthOf(query.Month), query.BranchId, cancellationToken);
}

/// <summary>Lays the pay of a month out with the names of the staff.</summary>
internal sealed class PaySheets(
    PayRoll payRoll,
    IPayPeriodRepository periods,
    IStaffQueries staffQueries,
    SchoolSettingsProvider settingsProvider,
    TimeProvider timeProvider)
{
    private static readonly UserRole[] _teachers = [UserRole.DrivingInstructor, UserRole.TheoryInstructor];

    /// <summary>Reads the pay of the staff who teach or are due something.</summary>
    /// <param name="month">The first day of the month.</param>
    /// <param name="branchId">Only staff of this branch.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<PayMonthDetails> GetAsync(DateOnly month, Guid? branchId, CancellationToken cancellationToken)
    {
        var countsPay = (await settingsProvider.GetAsync(cancellationToken)).CountsPay;
        var pay = await payRoll.GetAsync(month, cancellationToken);
        var staff = await staffQueries.GetListAsync(
            new StaffFilter(null, null, branchId, null), DataScope.SchoolWide, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        var last = await periods.GetLastMonthAsync(cancellationToken);
        var isOver = await payRoll.TodayAsync(cancellationToken) >= month.AddMonths(1);

        return new PayMonthDetails(
            month,
            pay.ClosedAtUtc,
            countsPay && isOver && pay.ClosedAtUtc is null && (last is null || last.Value.AddMonths(1) == month),
            pay.Currency,
            countsPay,
            [
                .. staff
                    .Where(row => pay.Lines.ContainsKey(row.Person.Id)
                        || (row.Person.IsActive && row.Person.Roles.Any(_teachers.Contains)))
                    .Select(row => Sheet(row.Person, pay, countsPay))
            ]);
    }

    /// <summary>Lays the pay of a staff member out.</summary>
    /// <param name="person">The staff member.</param>
    /// <param name="pay">The pay of the month.</param>
    /// <param name="showsPay">Whether the amounts are shown, or only the hours.</param>
    public static PaySheet Sheet(UserListItem person, PayMonth pay, bool showsPay)
    {
        var lines = pay.Lines.GetValueOrDefault(person.Id) ?? [];
        decimal HoursOf(PayLineKind kind) => lines.Where(line => line.Kind == kind).Sum(line => line.Hours ?? 0);

        return new PaySheet(
            person.Id,
            person.FullName(),
            person.PhotoDocumentId,
            person.Roles,
            HoursOf(PayLineKind.Driving),
            HoursOf(PayLineKind.Theory),
            HoursOf(PayLineKind.Burnt),
            HoursOf(PayLineKind.Exam),
            showsPay ? lines.Sum(line => line.Amount) : null,
            showsPay ? lines : [],
            showsPay && lines.Any(line => line is { Hours: > 0, Rate: null }),
            pay.Unmarked.GetValueOrDefault(person.Id));
    }
}

/// <summary>Reads the hours of the caller for a month, and the pay if the school shows it to the staff.</summary>
/// <param name="Month">Any day of the month.</param>
[RequireRoles(UserRole.Manager, UserRole.DrivingInstructor, UserRole.TheoryInstructor, UserRole.Administrator)]
public sealed record GetMyPayQuery(DateOnly Month) : IQuery<MyPay>;

/// <summary>The hours and the pay of the caller for a month.</summary>
/// <param name="Month">The first day of the month.</param>
/// <param name="ClosedAtUtc">When the month was closed, or <see langword="null"/> while it is open.</param>
/// <param name="Currency">The code of the currency.</param>
/// <param name="Sheet">The hours and the pay.</param>
public sealed record MyPay(DateOnly Month, DateTime? ClosedAtUtc, string Currency, PaySheet Sheet);

/// <summary>Handles <see cref="GetMyPayQuery"/>.</summary>
internal sealed class GetMyPayQueryHandler(
    PayRoll payRoll,
    IStaffQueries staffQueries,
    SchoolSettingsProvider settingsProvider,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IQueryHandler<GetMyPayQuery, MyPay>
{
    /// <inheritdoc />
    public async Task<Result<MyPay>> Handle(GetMyPayQuery query, CancellationToken cancellationToken)
    {
        var rules = (await settingsProvider.GetAsync(cancellationToken)).StaffRules;
        if (!rules.StaffSeeHours)
            return Result.Failure<MyPay>(ApplicationErrors.Pay.Hidden);

        var row = await staffQueries.GetAsync(
            currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        if (row is null)
            return Result.Failure<MyPay>(ApplicationErrors.NotFound<User>());

        var pay = await payRoll.GetAsync(PayRoll.MonthOf(query.Month), cancellationToken);

        return new MyPay(
            pay.Month, pay.ClosedAtUtc, pay.Currency, PaySheets.Sheet(row.Person, pay, rules is { CountsPay: true, StaffSeePay: true }));
    }
}

/// <summary>
/// Reads the lessons and the adjustments behind the pay of a month. The staff read their own, as far as the school shows it.
/// </summary>
/// <param name="Month">Any day of the month.</param>
/// <param name="UserId">The staff member; the caller when not given.</param>
[RequireRoles(UserRole.Manager, UserRole.DrivingInstructor, UserRole.TheoryInstructor, UserRole.Administrator)]
public sealed record GetPayWorkQuery(DateOnly Month, Guid? UserId = null) : IQuery<PayWork>;

/// <summary>Handles <see cref="GetPayWorkQuery"/>.</summary>
internal sealed class GetPayWorkQueryHandler(
    StaffAccess access, IPayQueries queries, SchoolSettingsProvider settingsProvider, LocalTimes localTimes)
    : IQueryHandler<GetPayWorkQuery, PayWork>
{
    /// <inheritdoc />
    public async Task<Result<PayWork>> Handle(GetPayWorkQuery query, CancellationToken cancellationToken)
    {
        var userResult = await access.LoadAsync(query.UserId, cancellationToken);
        if (userResult.IsFailure)
            return Result.Failure<PayWork>(userResult.Error);

        var rules = (await settingsProvider.GetAsync(cancellationToken)).StaffRules;
        if (!access.MayManage && !rules.StaffSeeHours)
            return Result.Failure<PayWork>(ApplicationErrors.Pay.Hidden);

        var (month, userId) = (PayRoll.MonthOf(query.Month), userResult.Value.Id);
        var zone = await localTimes.GetTimeZoneAsync(null, cancellationToken);
        var lessons = await queries.GetWorkAsync(
            PayRoll.StartOf(month, zone), PayRoll.StartOf(month.AddMonths(1), zone), userId, cancellationToken);
        var showsPay = rules.CountsPay && (access.MayManage || rules.StaffSeePay);
        var adjustments = showsPay ? await queries.GetAdjustmentsAsync(month, cancellationToken) : [];

        return new PayWork(
            lessons,
            [
                .. adjustments.Where(item => item.UserId == userId)
                    .Select(item => new PayAdjustmentItem(item.Id, item.Amount, item.Reason))
            ]);
    }
}

/// <summary>Reads the rates of a staff member with their history, the latest first.</summary>
/// <param name="UserId">The staff member.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record GetPayRatesQuery(Guid UserId) : IQuery<IReadOnlyList<PayRateItem>>;

/// <summary>Handles <see cref="GetPayRatesQuery"/>.</summary>
internal sealed class GetPayRatesQueryHandler(IPayQueries queries, IPayPeriodRepository periods)
    : IQueryHandler<GetPayRatesQuery, IReadOnlyList<PayRateItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<PayRateItem>>> Handle(GetPayRatesQuery query, CancellationToken cancellationToken)
    {
        var last = await periods.GetLastMonthAsync(cancellationToken);
        var rates = await queries.GetRatesAsync(query.UserId, cancellationToken);

        return Result.Success<IReadOnlyList<PayRateItem>>(
        [
            .. rates.Select(rate => new PayRateItem(
                rate.Id, rate.StartsOn, rate.Terms, last is null || PayRoll.MonthOf(rate.StartsOn) > last))
        ]);
    }
}

/// <summary>Exports the pay of a month for the accountant as an Excel workbook or a PDF document.</summary>
/// <param name="Month">Any day of the month.</param>
/// <param name="Format">The file format.</param>
/// <param name="BranchId">Only staff of this branch.</param>
[RequireRoles(UserRole.Administrator)]
[PersonalDataAccess(PersonalDataAction.ExportReport)]
public sealed record ExportPayQuery(DateOnly Month, ReportFormat Format, Guid? BranchId = null)
    : IQuery<ReportFile>, IPersonalDataAccessDetails
{
    /// <inheritdoc />
    string IPersonalDataAccessDetails.AccessDetails => string.Create(CultureInfo.InvariantCulture, $"Pay.{Month:yyyy-MM}.{Format}");
}

/// <summary>Handles <see cref="ExportPayQuery"/>.</summary>
internal sealed class ExportPayQueryHandler(
    PaySheets sheets, IReportRenderer renderer, IUserRepository userRepository, LocalTimes localTimes, ICurrentUser currentUser)
    : IQueryHandler<ExportPayQuery, ReportFile>
{
    /// <inheritdoc />
    public async Task<Result<ReportFile>> Handle(ExportPayQuery query, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(query.Format))
            return Result.Failure<ReportFile>(ApplicationErrors.Report.FormatNotDefined);

        var pay = await sheets.GetAsync(PayRoll.MonthOf(query.Month), query.BranchId, cancellationToken);
        var caller = await userRepository.GetByIdAsync(currentUser.GetRequiredUserId(), cancellationToken);
        var culture = (caller?.PreferredLanguage ?? SupportedLanguages.Default).ToCulture();
        var details = pay.ClosedAtUtc is { } closedAtUtc
            ? ReportTexts.Format(
                ReportTexts.PayClosed, culture, await localTimes.ToLocalAsync(closedAtUtc, null, cancellationToken), pay.Currency)
            : ReportTexts.Format(ReportTexts.PayOpen, culture, pay.Currency);
        var content = await renderer.RenderAsync(ReportDocuments.Pay(pay, [details], culture), query.Format, cancellationToken);

        return ReportFile.Of(string.Create(CultureInfo.InvariantCulture, $"pay-{pay.Month:yyyy-MM}"), query.Format, content);
    }
}
