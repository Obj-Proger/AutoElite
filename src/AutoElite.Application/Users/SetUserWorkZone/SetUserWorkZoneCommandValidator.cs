using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Users.SetUserWorkZone;

/// <summary>Checks that the branch identifiers are not empty and that a limited zone names the user's own branch.</summary>
internal sealed class SetUserWorkZoneCommandValidator : AbstractValidator<SetUserWorkZoneCommand>
{
    public SetUserWorkZoneCommandValidator()
    {
        RuleFor(command => command.BranchId)
            .NotEqual(Guid.Empty)
            .WithError(DomainErrors.User.BranchIdEmpty);

        RuleFor(command => command.BranchId)
            .NotNull()
            .When(command => !command.WorksInAllBranches)
            .WithError(DomainErrors.User.ZoneBranchRequired);

        RuleForEach(command => command.OtherBranchIds)
            .NotEqual(Guid.Empty)
            .WithError(DomainErrors.User.BranchIdEmpty);
    }
}
