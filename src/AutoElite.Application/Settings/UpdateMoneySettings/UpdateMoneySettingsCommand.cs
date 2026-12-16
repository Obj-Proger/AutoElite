namespace AutoElite.Application.Settings.UpdateMoneySettings;

/// <summary>
/// Replaces the section «Contract and money» of the settings: the currency offered by default for new courses,
/// contracts and payments, and the ways the school takes money, which the form of a new payment offers.
/// </summary>
/// <param name="DefaultCurrency">The ISO 4217 code of the currency offered by default; existing amounts keep theirs.</param>
/// <param name="AcceptedPaymentMethods">The ways the school takes money; at least one.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateMoneySettingsCommand(string? DefaultCurrency, IReadOnlyList<PaymentMethod>? AcceptedPaymentMethods) : ICommand;
