using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Places.GetPlaces;

/// <summary>Checks the branch filter.</summary>
internal sealed class GetPlacesQueryValidator : AbstractValidator<GetPlacesQuery>
{
    public GetPlacesQueryValidator()
    {
        RuleFor(query => query.BranchId)
            .NotEqual(Guid.Empty)
            .WithError(DomainErrors.Place.BranchIdEmpty);
    }
}
