using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Places.UpdatePlace;

/// <summary>Checks the address of a changed place. The name and the description are checked by the domain.</summary>
internal sealed class UpdatePlaceCommandValidator : AbstractValidator<UpdatePlaceCommand>
{
    public UpdatePlaceCommandValidator()
    {
        RuleFor(command => command.City).ValidCity();
        RuleFor(command => command.Street).ValidStreet();
    }
}
