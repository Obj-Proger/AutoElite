namespace AutoElite.Domain.Tests.Entities;

public class RolePermissionTests
{
    [Fact]
    public void Create_ApplicablePair_KeepsTheChoice()
    {
        var choice = RolePermission.Create(UserRole.Manager, Permission.RefundPayments, false).Value;

        choice.Id.Should().NotBeEmpty();
        choice.Role.Should().Be(UserRole.Manager);
        choice.Permission.Should().Be(Permission.RefundPayments);
        choice.IsGranted.Should().BeFalse();
    }

    [Fact]
    public void Create_PermissionNotApplicableToTheRole_FailsWithNotApplicable()
    {
        var result = RolePermission.Create(UserRole.Student, Permission.RefundPayments, true);

        result.Error.Should().Be(DomainErrors.RolePermission.NotApplicable);
    }

    [Fact]
    public void Set_ChangesWhetherTheRoleHoldsThePermission()
    {
        var choice = RolePermission.Create(UserRole.Manager, Permission.RefundPayments, false).Value;

        choice.Set(true);

        choice.IsGranted.Should().BeTrue();
    }
}
