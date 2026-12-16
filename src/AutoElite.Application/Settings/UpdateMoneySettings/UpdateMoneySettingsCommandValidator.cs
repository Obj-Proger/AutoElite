using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Settings.UpdateMoneySettings;

/// <summary>Checks the currency and that at least one defined payment method is chosen.</summary>
internal sealed class UpdateMoneySettingsCommandValidator : AbstractValidator<UpdateMoneySettingsCommand>
{
    public UpdateMoneySettingsCommandValidator()
    {
        RuleFor(command => command.DefaultCurrency).ValidatedBy(Currency.Create);
        RuleFor(command => command.AcceptedPaymentMethods)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithError(DomainErrors.SchoolSettings.NoPaymentMethods)
            .Must(methods => methods!.All(Enum.IsDefined))
            .WithError(DomainErrors.SchoolSettings.PaymentMethodNotDefined);
    }
}
