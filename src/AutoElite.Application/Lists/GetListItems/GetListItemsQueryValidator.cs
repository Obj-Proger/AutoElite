using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Lists.GetListItems;

/// <summary>Checks that the list is defined.</summary>
internal sealed class GetListItemsQueryValidator : AbstractValidator<GetListItemsQuery>
{
    public GetListItemsQueryValidator()
    {
        RuleFor(query => query.List).IsInEnum().WithError(DomainErrors.ListItem.ListNotDefined);
    }
}
