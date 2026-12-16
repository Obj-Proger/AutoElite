using AutoElite.Application.Common.Validation;
using FluentValidation;

namespace AutoElite.Application.Users.CompleteSignIn;

/// <summary>Checks that the challenge and the code are given.</summary>
internal sealed class CompleteSignInCommandValidator : AbstractValidator<CompleteSignInCommand>
{
    public CompleteSignInCommandValidator()
    {
        RuleFor(command => command.Challenge)
            .NotEmpty()
            .WithError(ApplicationErrors.Account.SignInChallengeInvalid);

        RuleFor(command => command.Code)
            .NotEmpty()
            .WithError(ApplicationErrors.Account.CodeEmpty);
    }
}
