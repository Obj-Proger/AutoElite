using AutoElite.Application.Permissions;
using AutoElite.Application.Permissions.UpdateRolePermissions;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Permissions;

public class UpdateRolePermissionsCommandValidatorTests
{
    private readonly UpdateRolePermissionsCommandValidator _validator = new();

    private IEnumerable<string> Codes(params RolePermissionChange[] changes) =>
        _validator.Validate(new UpdateRolePermissionsCommand(changes)).Errors.Select(failure => failure.ErrorCode);

    [Fact]
    public void Validate_ApplicableChanges_Passes()
    {
        var codes = Codes(
            new RolePermissionChange(UserRole.Manager, Permission.RefundPayments, false),
            new RolePermissionChange(UserRole.DrivingInstructor, Permission.ViewStudentContacts, false));

        codes.Should().BeEmpty();
    }

    [Fact]
    public void Validate_NoChanges_FailsWithChangesRequired()
    {
        Codes().Should().Equal(ApplicationErrors.Permissions.ChangesRequired.Code);
    }

    [Fact]
    public void Validate_SamePairTwice_FailsWithDuplicateChange()
    {
        var codes = Codes(
            new RolePermissionChange(UserRole.Manager, Permission.RefundPayments, false),
            new RolePermissionChange(UserRole.Manager, Permission.RefundPayments, true));

        codes.Should().Equal(ApplicationErrors.Permissions.DuplicateChange.Code);
    }

    [Theory]
    [InlineData(UserRole.Administrator, Permission.RefundPayments)]
    [InlineData(UserRole.Student, Permission.ViewStudentContacts)]
    [InlineData((UserRole)99, Permission.RefundPayments)]
    [InlineData(UserRole.Manager, (Permission)99)]
    public void Validate_PairTheSchoolCannotConfigure_FailsWithNotApplicable(UserRole role, Permission permission)
    {
        Codes(new RolePermissionChange(role, permission, true)).Should().Equal(DomainErrors.RolePermission.NotApplicable.Code);
    }
}
