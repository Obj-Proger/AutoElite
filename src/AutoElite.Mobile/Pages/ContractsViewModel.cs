using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The contracts of a student, the active ones first: the progress of the training in driving hours and theory
/// lessons, the quality score, the money paid and owed with the parts of the payment schedule, and the payments, from the
/// API or, without a network, from the device. An active contract with a debt is paid online on the page of the payment
/// service the school works with, which needs the network.
/// </summary>
public sealed class ContractsViewModel : ViewModel
{
    private readonly StudentContracts _contracts;
    private readonly StudentSchedule _schedule;
    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes a new instance of the <see cref="ContractsViewModel"/> class.</summary>
    /// <param name="contracts">The contracts of the student.</param>
    /// <param name="schedule">The lessons of the student, for the theory lessons they attended or missed.</param>
    /// <param name="timeProvider">The clock.</param>
    public ContractsViewModel(StudentContracts contracts, StudentSchedule schedule, TimeProvider timeProvider)
    {
        _contracts = contracts;
        _schedule = schedule;
        _timeProvider = timeProvider;
        RefreshCommand = new Command(async () => await RefreshAsync());
    }

    /// <summary>Gets the contracts.</summary>
    public IReadOnlyList<ContractEntry> Items
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets the past theory lessons of the student with whether they attended, the latest first.</summary>
    public IReadOnlyList<TheoryVisitEntry> TheoryVisits
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasTheoryVisits));
        }
    } = [];

    /// <summary>Gets a value indicating whether there are past theory lessons to show.</summary>
    public bool HasTheoryVisits => TheoryVisits.Count > 0;

    /// <summary>Gets what the page says when it has nothing to show, or <see langword="null"/>.</summary>
    public string? EmptyText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets that the contracts are from the device or could not be read, or <see langword="null"/>.</summary>
    public string? Notice
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNotice));
        }
    }

    /// <summary>Gets a value indicating whether there is a notice to show.</summary>
    public bool HasNotice => Notice is not null;

    /// <summary>Gets or sets a value indicating whether the page is being refreshed by pulling it down.</summary>
    public bool IsRefreshing
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that reads the contracts again.</summary>
    public Command RefreshCommand { get; }

    /// <summary>Reads the contracts, their cards and the payments.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        try
        {
            var contracts = await _contracts.ReadContractsAsync(CancellationToken.None);
            var payments = await _contracts.ReadPaymentsAsync(CancellationToken.None);
            var entries = new List<ContractEntry>();
            var firstDay = (DateOnly?)null;
            var offlineSince = contracts.IsFromCache ? contracts.SavedAt : (DateTimeOffset?)null;
            foreach (var contract in contracts.Value.OrderBy(contract => contract.Status == ContractStatus.Active ? 0 : 1))
            {
                if (contract.Id is not { } contractId)
                    continue;

                var details = await _contracts.ReadDetailsAsync(contractId, CancellationToken.None);
                if (details.IsFromCache && (offlineSince is null || details.SavedAt < offlineSince))
                    offlineSince = details.SavedAt;

                var money = await ReadMoneyAsync(contractId);
                entries.Add(Entry(details.Value, payments.Value.Where(payment => payment.ContractId == contractId), money));
                if (details.Value.StartDate is { } start
                    && DateOnly.FromDateTime(start.DateTime) is var day
                    && (firstDay is null || day < firstDay))
                {
                    firstDay = day;
                }
            }

            Items = entries;
            Notice = offlineSince is { } savedAt
                ? AppTexts.Format("Contracts.Offline", savedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
            EmptyText = entries.Count == 0 ? AppTexts.Get("Contracts.Empty") : null;
            TheoryVisits = firstDay is { } from ? await ReadVisitsAsync(from) : [];
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Items = [];
            Notice = AppTexts.Get("Contracts.Unavailable");
        }
    }

    /// <summary>
    /// An amount with the sign of its currency, such as "45 000 ₽", with kopecks or cents only when it has them, and
    /// with a space that does not break between them, so that a line never ends between the amount and its currency.
    /// </summary>
    /// <param name="amount">The amount.</param>
    /// <param name="currency">The ISO 4217 code of the currency, or <see langword="null"/> for an amount in none.</param>
    /// <returns>The amount in the language of the user.</returns>
    internal static string MoneyOf(double? amount, string? currency)
    {
        var value = amount ?? 0;
        var number = value.ToString(Math.Round(value % 1, 2) == 0 ? "N0" : "N2", CultureInfo.CurrentCulture);
        var sign = SignOf(currency);

        return sign.Length == 0 ? number : $"{number}\u00A0{sign}";
    }

    /// <summary>The sign of a currency, such as "₽", or its code when it has no common sign.</summary>
    /// <param name="currency">The ISO 4217 code of the currency, or <see langword="null"/>.</param>
    /// <returns>The sign, or an empty string for no currency.</returns>
    internal static string SignOf(string? currency) => currency?.ToUpperInvariant() switch
    {
        null or "" => string.Empty,
        "RUB" => "₽",
        "USD" => "$",
        "EUR" => "€",
        var code => code
    };

    // The schedule of a contract and whether it can be paid online; without it the card shows the rest.
    private async Task<ContractMoneyDetails?> ReadMoneyAsync(Guid contractId)
    {
        try
        {
            return (await _contracts.ReadMoneyAsync(contractId, CancellationToken.None)).Value;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    private ContractEntry Entry(ContractDetails contract, IEnumerable<PaymentItem> payments, ContractMoneyDetails? money)
    {
        var culture = CultureInfo.CurrentCulture;
        var completed = contract.CompletedPracticeHours ?? 0;
        var course = contract.CoursePracticeHours ?? 0;
        var state = contract.Status switch
        {
            ContractStatus.Active => AppTexts.Get("Contracts.Active"),
            ContractStatus.Completed => AppTexts.Get("Contracts.Completed"),
            _ => AppTexts.Get("Contracts.Terminated")
        };
        var debt = contract.DebtAmount ?? 0;
        var isActive = contract.Status == ContractStatus.Active;
        var overdue = SchedulePartEntry.OverdueOf(money);
        var toPay = Math.Min(SchedulePartEntry.NextPayment(money) ?? debt, debt);
        var canPay = isActive && toPay > 0 && money?.CanPayOnline == true && contract.Id is not null;
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

        return new ContractEntry
        {
            Course = contract.CourseName ?? string.Empty,
            Number = LessonTexts.DetailsOf(contract.Number, state),
            Practice = AppTexts.Format("Contracts.Practice", completed.ToString("0.##", culture), course),
            PracticeProgress = course > 0 ? Math.Clamp(completed / course, 0d, 1d) : 0,
            Theory = AppTexts.Format("Contracts.Theory", contract.AttendedTheoryLessons ?? 0),
            Quality = contract.QualityScore is { } quality
                ? AppTexts.Format("Contracts.Quality", quality.ToString("0.0", culture))
                : null,
            Money = debt > 0
                ? AppTexts.Format(
                    "Contracts.MoneyOwed",
                    MoneyOf(contract.PaidAmount, contract.Currency),
                    MoneyOf(contract.PriceAmount, contract.Currency),
                    MoneyOf(debt, contract.Currency))
                : AppTexts.Format(
                    "Contracts.MoneyPaid",
                    MoneyOf(contract.PaidAmount, contract.Currency),
                    MoneyOf(contract.PriceAmount, contract.Currency)),
            Overdue = isActive && overdue > 0 ? AppTexts.Format("Part.OverdueTotal", MoneyOf(overdue, contract.Currency)) : null,
            Parts = SchedulePartEntry.Of(money, today, showsReminders: false),
            PayText = canPay ? AppTexts.Format("Pay.Button", MoneyOf(toPay, contract.Currency)) : null,
            PayCommand = canPay ? new Command(async () => await PayAsync(contract, toPay)) : null,
            PayHint = !isActive || debt <= 0 ? null : canPay ? AppTexts.Get("Pay.Hint") : AppTexts.Get("Pay.AtSchool"),
            Payments = [.. payments.Select(PaymentLine.Of)]
        };
    }

    // Opens the payment in the payment service, then the page that waits for how it went.
    private async Task PayAsync(ContractDetails contract, double amount)
    {
        Notice = null;
        try
        {
            var started = await _contracts.StartOnlinePaymentAsync(contract.Id!.Value, amount, CancellationToken.None);
            if (started is not { PaymentId: { } paymentId, ConfirmationUrl: { Length: > 0 } url })
            {
                Notice = AppTexts.Get("Pay.NoPage");

                return;
            }

            await Browser.Default.OpenAsync(new Uri(url), BrowserLaunchMode.SystemPreferred);
            var request = new PaymentResultRequest(
                paymentId, contract.Id.Value, contract.Number ?? string.Empty, started.Amount ?? amount, started.Currency ?? contract.Currency);
            await Routes.OpenAsync(
                Routes.PaymentResult, new Dictionary<string, object> { [PaymentResultViewModel.PaymentParameter] = request });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    // The past theory lessons of the student, cancelled ones left out.
    private async Task<IReadOnlyList<TheoryVisitEntry>> ReadVisitsAsync(DateOnly from) =>
    [
        .. (await _schedule.ReadTheoryHistoryAsync(from, CancellationToken.None))
            .Where(item => item.Lesson?.Status != TheoryLessonStatus.Cancelled)
            .Select(Visit)
    ];

    // A past theory lesson with whether the student attended, or that it is not marked yet.
    private static TheoryVisitEntry Visit(StudentTheoryLessonItem item)
    {
        var lesson = item.Lesson!;
        var attended = item.IsPresent == true;

        return new TheoryVisitEntry
        {
            Topic = TheoryTexts.Topics(lesson.TopicTitles, lesson.TopicTitle),
            Details = LessonTexts.DetailsOf(
                lesson.StartUtc?.ToLocalTime().ToString("d MMMM", CultureInfo.CurrentCulture), lesson.InstructorName),
            State = item.IsPresent switch
            {
                true => AppTexts.Get("Lesson.Attended"),
                false => AppTexts.Get("Lesson.Absent"),
                null => AppTexts.Get("Study.NotMarked")
            },
            Icon = attended ? "check" : item.IsPresent == false ? "x" : "clock",
            Tone = attended ? StatusTone.Success : item.IsPresent == false ? StatusTone.Danger : StatusTone.Neutral
        };
    }

    /// <summary>
    /// A payment as a line: its day, amount and purpose, and its state unless it is confirmed; a confirmed payment that is
    /// partly refunded tells how much went back.
    /// </summary>
    /// <param name="payment">The payment.</param>
    /// <returns>The line.</returns>
    internal static string Payment(PaymentItem payment)
    {
        var state = payment.Status switch
        {
            PaymentStatus.Registered => AppTexts.Get("Payments.Registered"),
            PaymentStatus.Refunded => AppTexts.Get("Payments.Refunded"),
            PaymentStatus.Cancelled => AppTexts.Get("Payments.Cancelled"),
            PaymentStatus.Confirmed when payment.RefundedAmount is > 0 =>
                AppTexts.Format("Payments.RefundedPart", MoneyOf(payment.RefundedAmount, payment.Currency)),
            _ => null
        };

        return LessonTexts.DetailsOf(
            payment.RegisteredAtUtc?.ToLocalTime().ToString("d", CultureInfo.CurrentCulture),
            MoneyOf(payment.Amount, payment.Currency),
            payment.Purpose,
            state);
    }

    private async Task RefreshAsync()
    {
        try
        {
            await LoadAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }
}
