using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.AccessLog.ExportAccessLog;

/// <summary>Checks the format, the kind and that the period does not end before it starts.</summary>
internal sealed class ExportAccessLogQueryValidator : AbstractValidator<ExportAccessLogQuery>
{
    public ExportAccessLogQueryValidator()
    {
        RuleFor(query => query.Format)
            .IsInEnum()
            .WithError(ApplicationErrors.Report.FormatNotDefined);

        RuleFor(query => query.Kind)
            .IsInEnum()
            .WithError(ApplicationErrors.AccessLog.KindNotDefined);

        RuleFor(query => query.To)
            .GreaterThanOrEqualTo(query => query.From)
            .When(query => query.From is not null && query.To is not null)
            .WithError(ApplicationErrors.AccessLog.PeriodInvalid);
    }
}
