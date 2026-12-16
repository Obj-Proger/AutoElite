using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Lists.AddListItem;

/// <summary>Checks the list and the name.</summary>
internal sealed class AddListItemCommandValidator : AbstractValidator<AddListItemCommand>
{
    public AddListItemCommandValidator()
    {
        RuleFor(command => command.List).IsInEnum().WithError(DomainErrors.ListItem.ListNotDefined);
        RuleFor(command => command.Name)
            .NotEmpty()
            .WithError(DomainErrors.ListItem.NameEmpty)
            .MaximumLength(ListItem.MaxNameLength)
            .WithError(DomainErrors.ListItem.NameTooLong);
    }
}
