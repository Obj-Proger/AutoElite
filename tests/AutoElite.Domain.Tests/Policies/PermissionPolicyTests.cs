namespace AutoElite.Domain.Tests.Policies;

public class PermissionPolicyTests
{
    [Fact]
    public void Rules_ListEveryPermissionOnce()
    {
        PermissionPolicy.Rules.Select(rule => rule.Permission).Should().BeEquivalentTo(Enum.GetValues<Permission>());
        PermissionPolicy.Rules.Select(rule => rule.Permission).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Rules_NeverListTheAdministratorOrTheStudent()
    {
        PermissionPolicy.Rules.SelectMany(rule => rule.Roles).Select(entry => entry.Role)
            .Should().NotContain([UserRole.Administrator, UserRole.Student]);
    }

    [Fact]
    public void Rules_GrantEveryApplicableRoleByDefault_SoThatRolesKeepWhatTheyCouldDoBefore()
    {
        PermissionPolicy.Rules.SelectMany(rule => rule.Roles).Should().OnlyContain(entry => entry.GrantedByDefault);
    }

    [Theory]
    [InlineData(UserRole.Manager, Permission.RefundPayments, true)]
    [InlineData(UserRole.DrivingInstructor, Permission.ViewStudentContacts, true)]
    [InlineData(UserRole.TheoryInstructor, Permission.ViewStudentContacts, true)]
    [InlineData(UserRole.Manager, Permission.ViewStudentContacts, false)]
    [InlineData(UserRole.Administrator, Permission.RefundPayments, false)]
    [InlineData(UserRole.Student, Permission.ManageDrivingBookings, false)]
    public void AppliesTo_ReturnsWhetherTheSchoolCanChangeThePermissionForTheRole(
        UserRole role, Permission permission, bool expected)
    {
        PermissionPolicy.AppliesTo(role, permission).Should().Be(expected);
    }

    [Theory]
    [InlineData(UserRole.Administrator, Permission.ViewRevenue, true)]
    [InlineData(UserRole.Manager, Permission.ViewRevenue, true)]
    [InlineData(UserRole.Student, Permission.ViewRevenue, false)]
    [InlineData(UserRole.DrivingInstructor, Permission.RefundPayments, false)]
    public void IsGrantedByDefault_ReturnsTheDefault(UserRole role, Permission permission, bool expected)
    {
        PermissionPolicy.IsGrantedByDefault(role, permission).Should().Be(expected);
    }

    [Fact]
    public void CanConfigure_ApplicablePair_Succeeds()
    {
        PermissionPolicy.CanConfigure(UserRole.Manager, Permission.ManageUsers).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void CanConfigure_UndefinedRole_FailsWithRoleNotDefined()
    {
        PermissionPolicy.CanConfigure((UserRole)99, Permission.ManageUsers).Error
            .Should().Be(DomainErrors.RolePermission.RoleNotDefined);
    }

    [Fact]
    public void CanConfigure_UndefinedPermission_FailsWithPermissionNotDefined()
    {
        PermissionPolicy.CanConfigure(UserRole.Manager, (Permission)99).Error
            .Should().Be(DomainErrors.RolePermission.PermissionNotDefined);
    }

    [Fact]
    public void CanConfigure_Administrator_FailsWithNotApplicable()
    {
        PermissionPolicy.CanConfigure(UserRole.Administrator, Permission.ManageUsers).Error
            .Should().Be(DomainErrors.RolePermission.NotApplicable);
    }

    [Fact]
    public void RuleOf_PermissionOutsideTheCatalog_Throws()
    {
        var act = () => PermissionPolicy.RuleOf((Permission)99);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void RuleOf_ReturnsTheAreaOfThePermission()
    {
        PermissionPolicy.RuleOf(Permission.ExportReports).Area.Should().Be(PermissionArea.Reports);
    }
}
