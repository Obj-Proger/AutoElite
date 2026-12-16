using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Lists.ReorderListItems;

/// <summary>Checks the list and that no item is named twice.</summary>
internal sealed class ReorderListItemsCommandValidator : AbstractValidator<ReorderListItemsCommand>
{
    public ReorderListItemsCommandValidator()
    {
        RuleFor(command => command.List).IsInEnum().WithError(DomainErrors.ListItem.ListNotDefined);
        RuleFor(command => command.ItemIds)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithError(ApplicationErrors.Lists.OrderMismatch)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithError(ApplicationErrors.Lists.OrderMismatch);
    }
}
