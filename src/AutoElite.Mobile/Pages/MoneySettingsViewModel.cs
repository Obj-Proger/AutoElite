using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The contract and money, a section of the settings of the school: the currency new courses, contracts and payments
/// start in, and the ways the school takes money, of which at least one stays on.
/// </summary>
public sealed class MoneySettingsViewModel : SettingsSectionViewModel
{
    private readonly SchoolAdministration _school;

    /// <summary>Initializes a new instance of the <see cref="MoneySettingsViewModel"/> class.</summary>
    /// <param name="school">The settings of the school.</param>
    public MoneySettingsViewModel(SchoolAdministration school)
    {
        _school = school;
        Currency = new SettingValue<int>(0, index => SettingsTexts.Currencies[Math.Clamp(index, 0, SettingsTexts.Currencies.Count - 1)], Recount);
        Methods =
        [
            .. Enum.GetValues<PaymentMethod>().Select(method => new PaymentMethodChoice(
                method,
                AppTexts.Get($"Payment.{method}"),
                AppTexts.Get($"SchoolSettings.MethodHint.{method}"),
                new SettingValue<bool>(true, isOn => AppTexts.Get(isOn ? "Settings.On" : "Settings.Off"), Recount)))
        ];
    }

    /// <summary>Gets the currencies to choose from.</summary>
    public IReadOnlyList<string> Currencies { get; } = SettingsTexts.Currencies;

    /// <summary>Gets the default currency, by its position among <see cref="Currencies"/>.</summary>
    public SettingValue<int> Currency { get; }

    /// <summary>Gets the ways of paying, each on or off.</summary>
    public IReadOnlyList<PaymentMethodChoice> Methods { get; }

    /// <inheritdoc />
    protected override async Task<DateTimeOffset?> ReadAsync(CancellationToken cancellationToken)
    {
        var settings = await _school.ReadSettingsAsync(cancellationToken);
        var saved = settings.Value;
        Currency.Reset(Math.Max(0, SettingsTexts.Currencies.ToList().IndexOf(saved.DefaultCurrency ?? string.Empty)));
        var accepted = saved.AcceptedPaymentMethods?.OfType<PaymentMethod>().ToHashSet() ?? [];
        foreach (var choice in Methods)
            choice.IsAccepted.Reset(accepted.Contains(choice.Method));

        return settings.IsFromCache ? settings.SavedAt : null;
    }

    /// <inheritdoc />
    protected override int CountChanges() => (Currency.IsChanged ? 1 : 0) + Methods.Count(choice => choice.IsAccepted.IsChanged);

    /// <inheritdoc />
    protected override void CancelChanges()
    {
        Currency.Cancel();
        foreach (var choice in Methods)
            choice.IsAccepted.Cancel();
    }

    /// <inheritdoc />
    protected override string? Validate() =>
        Methods.Any(choice => choice.IsAccepted.Value) ? null : AppTexts.Get("SchoolSettings.NoMethods");

    /// <inheritdoc />
    protected override Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _school.SaveMoneyAsync(
            new UpdateMoneySettingsCommand
            {
                DefaultCurrency = SettingsTexts.Currencies[Currency.Value],
                AcceptedPaymentMethods = [.. Methods.Where(choice => choice.IsAccepted.Value).Select(choice => (PaymentMethod?)choice.Method)]
            },
            cancellationToken);
}

/// <summary>A way of paying in the settings of the school, with whether the school takes it.</summary>
/// <param name="Method">The way of paying.</param>
/// <param name="Name">Its name.</param>
/// <param name="Hint">How the money comes this way.</param>
/// <param name="IsAccepted">Whether the school takes it.</param>
public sealed record PaymentMethodChoice(PaymentMethod Method, string Name, string Hint, SettingValue<bool> IsAccepted);
