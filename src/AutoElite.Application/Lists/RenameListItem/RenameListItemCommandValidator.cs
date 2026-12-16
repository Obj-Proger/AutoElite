using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Lists.RenameListItem;

/// <summary>Checks the length of the name; whether it may be empty depends on the item.</summary>
internal sealed class RenameListItemCommandValidator : AbstractValidator<RenameListItemCommand>
{
    public RenameListItemCommandValidator()
    {
        RuleFor(command => command.Name).MaximumLength(ListItem.MaxNameLength).WithError(DomainErrors.ListItem.NameTooLong);
    }
}
