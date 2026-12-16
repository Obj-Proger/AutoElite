using AutoElite.Application.Common.Pagination;
using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.AccessLog.GetAccessLog;

/// <summary>Checks the page, the kind and that the period does not end before it starts.</summary>
internal sealed class GetAccessLogQueryValidator : PagedQueryValidator<GetAccessLogQuery>
{
    public GetAccessLogQueryValidator()
    {
        RuleFor(query => query.Kind)
            .IsInEnum()
            .WithError(ApplicationErrors.AccessLog.KindNotDefined);

        RuleFor(query => query.To)
            .GreaterThanOrEqualTo(query => query.From)
            .When(query => query.From is not null && query.To is not null)
            .WithError(ApplicationErrors.AccessLog.PeriodInvalid);
    }
}
