namespace AutoElite.Application.Settings.UpdateMoneySettings;

/// <summary>Applies the money settings to the settings record, creating it first if the school has none yet.</summary>
internal sealed class UpdateMoneySettingsCommandHandler(SchoolSettingsProvider settingsProvider)
    : ICommandHandler<UpdateMoneySettingsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateMoneySettingsCommand command, CancellationToken cancellationToken)
    {
        var currencyResult = Currency.Create(command.DefaultCurrency);
        if (currencyResult.IsFailure)
            return Result.Failure(currencyResult.Error);

        var settings = await settingsProvider.GetAsync(cancellationToken);

        return settings.UpdateMoney(currencyResult.Value, command.AcceptedPaymentMethods ?? []);
    }
}
