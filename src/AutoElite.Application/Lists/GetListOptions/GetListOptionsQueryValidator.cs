using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Lists.GetListOptions;

/// <summary>Checks that the list is defined.</summary>
internal sealed class GetListOptionsQueryValidator : AbstractValidator<GetListOptionsQuery>
{
    public GetListOptionsQueryValidator()
    {
        RuleFor(query => query.List).IsInEnum().WithError(DomainErrors.ListItem.ListNotDefined);
    }
}
