using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Payments.Refunds.RefundContract;

/// <summary>Checks the way and the day of termination; the amount and the reason are checked by the domain.</summary>
internal sealed class RefundContractCommandValidator : AbstractValidator<RefundContractCommand>
{
    public RefundContractCommandValidator()
    {
        RuleFor(command => command.Way)
            .IsInEnum()
            .WithError(ApplicationErrors.Refund.WayNotDefined);

        RuleFor(command => command.TerminatedOn)
            .NotNull()
            .When(command => command.Terminate)
            .WithError(ApplicationErrors.Refund.TerminationDateRequired);
    }
}
