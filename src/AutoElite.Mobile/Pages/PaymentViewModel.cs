using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A payment that a manager records towards a contract: the amount, chosen among what the payment schedule suggests
/// (the part that is overdue or next, the whole debt) or typed, how the student paid, the number of the receipt of the
/// office, what for, and whether the money is received, in which case it counts towards the debt at once; otherwise the
/// payment waits for its confirmation on the card of the student. Without a network the payment waits on the device and
/// is sent when the network returns; it is recorded once however often it is sent.
/// </summary>
public sealed class PaymentViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the <see cref="PaymentRequest"/>.</summary>
    public const string ContractParameter = "contract";

    // The ways of paying at the office; an online payment comes through the payment gateway.
    private static readonly PaymentMethod[] _methods = [PaymentMethod.Cash, PaymentMethod.BankCard, PaymentMethod.BankTransfer];

    private readonly StudentDirectory _directory;
    private readonly SchoolRules _rules;
    private readonly OfflineSynchronizer _synchronizer;
    private PaymentRequest? _request;

    // The identifier of the payment, chosen once for the page, so that sending it again records it once.
    private Guid _paymentId = Guid.CreateVersion7();

    // The ways of paying offered, those of the office that the school accepts.
    private IReadOnlyList<PaymentMethod> _offered = _methods;

    /// <summary>Initializes a new instance of the <see cref="PaymentViewModel"/> class.</summary>
    /// <param name="directory">The students of the school and their contracts.</param>
    /// <param name="rules">The rules of the school, with the ways it takes money.</param>
    /// <param name="synchronizer">Sends the actions taken without a network.</param>
    public PaymentViewModel(StudentDirectory directory, SchoolRules rules, OfflineSynchronizer synchronizer)
    {
        _directory = directory;
        _rules = rules;
        _synchronizer = synchronizer;
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy);
        Purpose = AppTexts.Get("Payment.DefaultPurpose");
        Methods = MethodChoices(_methods);
    }

    /// <summary>Gets the number and the course of the contract.</summary>
    public string Contract
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the amounts the payment schedule suggests, and another sum to type.</summary>
    public IReadOnlyList<ChoiceEntry> Amounts
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasAmounts));
        }
    } = [];

    /// <summary>Gets a value indicating whether the payment schedule suggests amounts.</summary>
    public bool HasAmounts => Amounts.Count > 0;

    /// <summary>Gets or sets the amount as typed.</summary>
    public string Amount
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(SaveText));
        }
    } = string.Empty;

    /// <summary>Gets the currency of the contract.</summary>
    public string Currency
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the ways of paying the school accepts at the office.</summary>
    public IReadOnlyList<ChoiceEntry> Methods
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets the number of the receipt the office gave, if any.</summary>
    public string ReceiptNumber
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets what the payment is for.</summary>
    public string Purpose
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the money is received, so that the payment counts at once.</summary>
    public bool IsReceived
    {
        get;
        set => SetProperty(ref field, value);
    } = true;

    /// <summary>Gets the text of the button: the amount to take when it is typed.</summary>
    public string SaveText => TryParseAmount(Amount, out var amount)
        ? AppTexts.Format("Payment.Take", ContractsViewModel.MoneyOf(amount, Currency))
        : AppTexts.Get("Payment.Save");

    /// <summary>Gets why the payment cannot be recorded.</summary>
    public string? Message
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasMessage));
        }
    }

    /// <summary>Gets a value indicating whether there is a message to show.</summary>
    public bool HasMessage => Message is not null;

    /// <summary>Gets a value indicating whether the payment is being recorded.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                SaveCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that records the payment and closes the page.</summary>
    public Command SaveCommand { get; }

    private PaymentMethod Method =>
        _offered[Math.Clamp(Methods.ToList().FindIndex(choice => choice.IsChosen), 0, _offered.Count - 1)];

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(ContractParameter, out var value) || value is not PaymentRequest request)
            return;

        _request = request;
        _paymentId = Guid.CreateVersion7();
        Contract = request.Title;
        Currency = ContractsViewModel.SignOf(request.Currency);
        Message = null;
        ReceiptNumber = string.Empty;
        Amounts = AmountChoices(request.Amounts ?? []);
        if (Amounts.Count > 0)
        {
            Amounts[0].ChooseCommand.Execute(null);
        }
        else
        {
            Amount = request.Debt > 0 ? request.Debt.ToString("0.##", CultureInfo.CurrentCulture) : string.Empty;
            Purpose = AppTexts.Get("Payment.DefaultPurpose");
        }

        _ = ReadMethodsAsync();
    }

    // A short name, so that three ways fit side by side as segments on a phone.
    private static string NameOf(PaymentMethod method) => method switch
    {
        PaymentMethod.BankCard => AppTexts.Get("Payment.CardShort"),
        PaymentMethod.BankTransfer => AppTexts.Get("Payment.TransferShort"),
        _ => MoneyViewModel.MethodName(method)
    };

    // The suggested amounts as chips, then another sum, which leaves the amount to type.
    private List<ChoiceEntry> AmountChoices(IReadOnlyList<PaymentAmount> amounts)
    {
        if (amounts.Count == 0)
            return [];

        var choices = new List<ChoiceEntry>();
        foreach (var suggested in amounts)
        {
            choices.Add(new ChoiceEntry
            {
                Name = suggested.Name,
                ChooseCommand = new Command(() =>
                {
                    Choose(choices, suggested.Name);
                    Amount = suggested.Amount.ToString("0.##", CultureInfo.CurrentCulture);
                    Purpose = suggested.Purpose;
                })
            });
        }

        var other = AppTexts.Get("Payment.OtherChoice");
        choices.Add(new ChoiceEntry
        {
            Name = other,
            ChooseCommand = new Command(() =>
            {
                Choose(choices, other);
                Amount = string.Empty;
                Purpose = AppTexts.Get("Payment.DefaultPurpose");
            })
        });

        return choices;
    }

    private static List<ChoiceEntry> MethodChoices(IReadOnlyList<PaymentMethod> methods)
    {
        var choices = new List<ChoiceEntry>();
        foreach (var method in methods)
        {
            var name = NameOf(method);
            choices.Add(new ChoiceEntry { Name = name, ChooseCommand = new Command(() => Choose(choices, name)) });
        }

        choices[0].IsChosen = true;

        return choices;
    }

    private static void Choose(IEnumerable<ChoiceEntry> choices, string name)
    {
        foreach (var choice in choices)
            choice.IsChosen = choice.Name == name;
    }

    // Offers only the ways the school accepts; when the settings cannot be read, the API refuses a way it does not take.
    private async Task ReadMethodsAsync()
    {
        if (await _rules.ReadAcceptedPaymentMethodsAsync(CancellationToken.None) is not { } accepted)
            return;

        var offered = _methods.Where(accepted.Contains).ToList();
        if (offered.Count == 0)
            return;

        _offered = offered;
        Methods = MethodChoices(offered);
    }

    private static bool TryParseAmount(string text, out double amount)
    {
        var parsed = double.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out amount)
            || double.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
        amount = Math.Round(amount, 2);

        return parsed && amount > 0;
    }

    private async Task SaveAsync()
    {
        if (_request is not { } request)
            return;

        if (!TryParseAmount(Amount, out var amount))
        {
            Message = AppTexts.Get("Payment.WrongAmount");

            return;
        }

        IsBusy = true;
        Message = null;
        var payment = new RegisterContractPayment(
            _paymentId,
            request.ContractId,
            (decimal)amount,
            Method,
            Purpose.Trim(),
            IsReceived,
            string.IsNullOrWhiteSpace(ReceiptNumber) ? null : ReceiptNumber.Trim());
        try
        {
            await _directory.RegisterPaymentAsync(payment, CancellationToken.None);
            await Shell.Current.GoToAsync("..");
        }
        catch (ApiException exception) when (exception.ResponseStatusCode is >= 400 and < 500 and not (401 or 408 or 429))
        {
            // The school refused the payment, and says why.
            Message = ProblemTexts.Of(exception);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The API could not be reached: the payment waits on the device and goes when the network returns.
            var result = await _synchronizer.SubmitAsync(payment, CancellationToken.None);
            await Shell.Current.DisplayAlertAsync(
                AppTexts.Get("Payment.Title"),
                result.IsComplete ? AppTexts.Get("Payment.Recorded") : AppTexts.Get("Payment.Queued"),
                AppTexts.Get("Common.Ok"));
            await Shell.Current.GoToAsync("..");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
