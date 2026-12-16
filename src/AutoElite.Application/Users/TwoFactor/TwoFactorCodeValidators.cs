using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Users.TwoFactor;

/// <summary>Checks that the code from the app is given.</summary>
internal sealed class EnableTwoFactorCommandValidator : AbstractValidator<EnableTwoFactorCommand>
{
    public EnableTwoFactorCommandValidator() =>
        RuleFor(command => command.Code).NotEmpty().WithError(ApplicationErrors.Account.CodeEmpty);
}

/// <summary>Checks that the code from the app is given.</summary>
internal sealed class RenewRecoveryCodesCommandValidator : AbstractValidator<RenewRecoveryCodesCommand>
{
    public RenewRecoveryCodesCommandValidator() =>
        RuleFor(command => command.Code).NotEmpty().WithError(ApplicationErrors.Account.CodeEmpty);
}

/// <summary>Checks that the code from the app is given.</summary>
internal sealed class DisableTwoFactorCommandValidator : AbstractValidator<DisableTwoFactorCommand>
{
    public DisableTwoFactorCommandValidator() =>
        RuleFor(command => command.Code).NotEmpty().WithError(ApplicationErrors.Account.CodeEmpty);
}
