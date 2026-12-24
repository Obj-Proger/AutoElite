using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// How an online payment went, shown while the student pays on the page of the payment service and after: it asks the
/// service every few seconds while the page is shown, until the payment is paid or not, and then shows the payment
/// schedule of the contract as it now stands. A payment that did not go through can be tried again from the contracts.
/// </summary>
public sealed class PaymentResultViewModel : ViewModel, IQueryAttributable, IDisposable
{
    /// <summary>The name of the parameter with the <see cref="PaymentResultRequest"/>.</summary>
    public const string PaymentParameter = "payment";

    // How often and how long the service is asked: long enough to pay on its page, then the student asks.
    private static readonly TimeSpan _pause = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan _patience = TimeSpan.FromMinutes(10);

    private readonly StudentContracts _contracts;
    private readonly TimeProvider _timeProvider;
    private PaymentResultRequest? _request;
    private CancellationTokenSource? _watching;

    /// <summary>Initializes a new instance of the <see cref="PaymentResultViewModel"/> class.</summary>
    /// <param name="contracts">The contracts of the student.</param>
    /// <param name="timeProvider">The clock.</param>
    public PaymentResultViewModel(StudentContracts contracts, TimeProvider timeProvider)
    {
        _contracts = contracts;
        _timeProvider = timeProvider;
        DoneCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
        CheckCommand = new Command(Watch, () => !IsWatching);
        Title = AppTexts.Get("PayResult.Waiting");
    }

    /// <summary>Gets how the payment stands, such as «Оплачено».</summary>
    public string Title
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the amount and the contract of the payment.</summary>
    public string What
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets why the payment did not go through, or what to do while it waits; <see langword="null"/> once paid.</summary>
    public string? Hint
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasHint));
        }
    }

    /// <summary>Gets a value indicating whether there is a hint to show.</summary>
    public bool HasHint => Hint is not null;

    /// <summary>Gets the icon of the state: a check once paid, a cross when not, a clock while waiting.</summary>
    public string Icon
    {
        get;
        private set => SetProperty(ref field, value);
    } = "clock";

    /// <summary>Gets the tone of the state.</summary>
    public StatusTone Tone
    {
        get;
        private set => SetProperty(ref field, value);
    } = StatusTone.Warning;

    /// <summary>Gets the parts of the payment schedule of the contract as it stands.</summary>
    public IReadOnlyList<SchedulePartEntry> Parts
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasParts));
        }
    } = [];

    /// <summary>Gets a value indicating whether the schedule is shown.</summary>
    public bool HasParts => Parts.Count > 0;

    /// <summary>Gets a value indicating whether the service is being asked.</summary>
    public bool IsWatching
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                CheckCommand.ChangeCanExecute();
                OnPropertyChanged(nameof(CanCheck));
            }
        }
    }

    /// <summary>Gets a value indicating whether the student may ask again: the payment waits and the page stopped asking.</summary>
    public bool CanCheck => !IsWatching && Tone == StatusTone.Warning;

    /// <summary>Gets the command that closes the page.</summary>
    public Command DoneCommand { get; }

    /// <summary>Gets the command that asks the service again.</summary>
    public Command CheckCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(PaymentParameter, out var value) || value is not PaymentResultRequest request)
            return;

        _request = request;
        What = AppTexts.Format("PayResult.What", ContractsViewModel.MoneyOf(request.Amount, request.Currency), request.Number);
        Hint = AppTexts.Get("PayResult.WaitingHint");
    }

    /// <summary>Starts asking the service while the page is shown.</summary>
    public void Watch()
    {
        _watching?.Cancel();
        _watching?.Dispose();
        _watching = new CancellationTokenSource();
        _ = WatchAsync(_watching.Token);
    }

    /// <summary>Stops asking once the page is left.</summary>
    public void StopWatching()
    {
        _watching?.Cancel();
        IsWatching = false;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _watching?.Cancel();
        _watching?.Dispose();
        _watching = null;
    }

    private async Task WatchAsync(CancellationToken cancellationToken)
    {
        if (_request is not { } request)
            return;

        IsWatching = true;
        var until = _timeProvider.GetUtcNow() + _patience;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var state = await CheckAsync(request, cancellationToken);
                if (state is not null and not PaymentStatus.Registered || _timeProvider.GetUtcNow() > until)
                    break;

                await Task.Delay(_pause, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // The page was left.
        }
        finally
        {
            IsWatching = false;
        }
    }

    // Asks the service once and shows the answer; a failure to ask leaves the payment waiting.
    private async Task<PaymentStatus?> CheckAsync(PaymentResultRequest request, CancellationToken cancellationToken)
    {
        OnlinePaymentState? state;
        try
        {
            state = await _contracts.CheckPaymentAsync(request.PaymentId, cancellationToken);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Hint = ProblemTexts.Of(exception);

            return null;
        }

        switch (state?.Status)
        {
            case PaymentStatus.Confirmed:
                Show(AppTexts.Get("PayResult.Paid"), "check", StatusTone.Success, hint: null);
                await ReadScheduleAsync(request);
                break;
            case PaymentStatus.Cancelled:
                Show(
                    AppTexts.Get("PayResult.NotPaid"),
                    "x",
                    StatusTone.Danger,
                    string.IsNullOrWhiteSpace(state.Reason) ? AppTexts.Get("PayResult.NotCharged") : $"{state.Reason} {AppTexts.Get("PayResult.NotCharged")}");
                break;
            case PaymentStatus.Refunded:
                Show(AppTexts.Get("PayResult.Refunded"), "wallet", StatusTone.Neutral, hint: null);
                break;
            default:
                Show(AppTexts.Get("PayResult.Waiting"), "clock", StatusTone.Warning, AppTexts.Get("PayResult.WaitingHint"));
                break;
        }

        return state?.Status;
    }

    private void Show(string title, string icon, StatusTone tone, string? hint)
    {
        Title = title;
        Icon = icon;
        Tone = tone;
        Hint = hint;
        OnPropertyChanged(nameof(CanCheck));
    }

    // The schedule once the payment counts, read again from the API.
    private async Task ReadScheduleAsync(PaymentResultRequest request)
    {
        try
        {
            var money = await _contracts.ReadMoneyAsync(request.ContractId, CancellationToken.None);
            Parts = SchedulePartEntry.Of(money.Value, DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime), showsReminders: false);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Parts = [];
        }
    }
}
