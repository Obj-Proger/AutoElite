using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Places.CreatePlace;

/// <summary>Checks the address of a new place. The name and the description are checked by the domain.</summary>
internal sealed class CreatePlaceCommandValidator : AbstractValidator<CreatePlaceCommand>
{
    public CreatePlaceCommandValidator()
    {
        RuleFor(command => command.City).ValidCity();
        RuleFor(command => command.Street).ValidStreet();
    }
}
