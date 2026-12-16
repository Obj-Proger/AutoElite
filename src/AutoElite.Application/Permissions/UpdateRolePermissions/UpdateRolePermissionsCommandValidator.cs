using AutoElite.Application.Common.Validation;
using AutoElite.Domain.Policies;
using FluentValidation;

namespace AutoElite.Application.Permissions.UpdateRolePermissions;

/// <summary>Checks that each change names a pair the school can configure, and names it once.</summary>
internal sealed class UpdateRolePermissionsCommandValidator : AbstractValidator<UpdateRolePermissionsCommand>
{
    public UpdateRolePermissionsCommandValidator()
    {
        RuleFor(command => command.Changes)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithError(ApplicationErrors.Permissions.ChangesRequired)
            .Must(changes => changes.Count > 0)
            .WithError(ApplicationErrors.Permissions.ChangesRequired)
            .Must(changes => changes.DistinctBy(change => (change.Role, change.Permission)).Count() == changes.Count)
            .WithError(ApplicationErrors.Permissions.DuplicateChange);

        RuleForEach(command => command.Changes)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithError(ApplicationErrors.Permissions.ChangesRequired)
            .Must(change => PermissionPolicy.CanConfigure(change.Role, change.Permission).IsSuccess)
            .WithError(DomainErrors.RolePermission.NotApplicable);
    }
}
