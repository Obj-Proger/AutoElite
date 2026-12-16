using AutoElite.Application.Common.Authorization;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Permissions;

public class RolePermissionsTests
{
    private readonly FakeRolePermissionRepository _choices = new();

    private IPermissions For(params UserRole[] roles) => _choices.For(FakeCurrentUser.SignedIn(roles));

    [Fact]
    public async Task IsGranted_NoChoices_ReturnsTheDefaults()
    {
        var permissions = For(UserRole.Manager);

        (await permissions.IsGrantedAsync(UserRole.Manager, Permission.RefundPayments)).Should().BeTrue();
        (await permissions.IsGrantedAsync(UserRole.DrivingInstructor, Permission.ViewStudentContacts)).Should().BeTrue();
        (await permissions.IsGrantedAsync(UserRole.Student, Permission.RefundPayments)).Should().BeFalse();
    }

    [Fact]
    public async Task IsGranted_SchoolForbadeIt_ReturnsFalse()
    {
        _choices.With(UserRole.Manager, Permission.RefundPayments, false);

        (await For(UserRole.Manager).IsGrantedAsync(UserRole.Manager, Permission.RefundPayments)).Should().BeFalse();
    }

    [Fact]
    public async Task IsGranted_Administrator_AlwaysReturnsTrue()
    {
        (await For(UserRole.Administrator).IsGrantedAsync(UserRole.Administrator, Permission.ViewRevenue)).Should().BeTrue();
    }

    [Fact]
    public async Task Allows_RoleTheCallerDoesNotHold_ReturnsFalse()
    {
        var permissions = For(UserRole.Student);

        (await permissions.AllowsAsync(Permission.RefundPayments, [UserRole.Manager])).Should().BeFalse();
    }

    [Fact]
    public async Task Allows_InstructorWhoIsAlsoManagerWhileInstructorsMayNotSeeContacts_ReturnsTrueThroughTheManager()
    {
        _choices.With(UserRole.DrivingInstructor, Permission.ViewStudentContacts, false);
        var permissions = For(UserRole.DrivingInstructor, UserRole.Manager);

        (await permissions.AllowsAsync(Permission.ViewStudentContacts, [UserRole.DrivingInstructor, UserRole.Manager]))
            .Should().BeTrue();
        (await permissions.AllowsAsync(Permission.ViewStudentContacts, [UserRole.DrivingInstructor])).Should().BeFalse();
    }

    [Fact]
    public async Task GrantedTo_ManagerWithOneForbiddenPermission_ListsTheOthersInCatalogOrder()
    {
        _choices.With(UserRole.Manager, Permission.ViewRevenue, false);

        var granted = await For(UserRole.Manager).GrantedToAsync([UserRole.Manager]);

        granted.Should().Equal(
            Permission.ChangeContractPrice, Permission.TerminateContract, Permission.RefundPayments, Permission.CancelPayments,
            Permission.ManageDrivingBookings, Permission.ManageStudyGroups, Permission.ManageUsers, Permission.ViewAnalytics,
            Permission.ExportReports);
    }

    [Fact]
    public async Task GrantedTo_Administrator_ListsEveryPermission()
    {
        var granted = await For(UserRole.Administrator).GrantedToAsync([UserRole.Administrator]);

        granted.Should().BeEquivalentTo(Enum.GetValues<Permission>());
    }

    [Fact]
    public async Task GrantedTo_Student_ListsNothing()
    {
        (await For(UserRole.Student).GrantedToAsync([UserRole.Student])).Should().BeEmpty();
    }
}
