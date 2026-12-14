using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Settings.UpdateSchoolProfile;

/// <summary>Checks the optional phone and email; the name and the description are the domain's rules.</summary>
internal sealed class UpdateSchoolProfileCommandValidator : AbstractValidator<UpdateSchoolProfileCommand>
{
    public UpdateSchoolProfileCommandValidator()
    {
        When(command => !string.IsNullOrWhiteSpace(command.Phone), () => RuleFor(command => command.Phone).ValidPhone());
        When(command => !string.IsNullOrWhiteSpace(command.Email), () => RuleFor(command => command.Email).ValidEmail());
    }
}
