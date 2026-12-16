using AutoElite.Application.Permissions;
using AutoElite.Application.Permissions.GetRolePermissions;
using AutoElite.Application.Permissions.UpdateRolePermissions;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Permissions;

public class RolePermissionHandlerTests
{
    private readonly FakeRolePermissionRepository _choices = new();

    private Task<Result> Update(params RolePermissionChange[] changes) =>
        new UpdateRolePermissionsCommandHandler(_choices)
            .Handle(new UpdateRolePermissionsCommand(changes), TestContext.Current.CancellationToken);

    private Task<Result<RolePermissionMatrix>> Get() =>
        new GetRolePermissionsQueryHandler(_choices.For(FakeCurrentUser.SignedIn(UserRole.Administrator)))
            .Handle(new GetRolePermissionsQuery(), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Update_ChoiceDifferentFromTheDefault_KeepsIt()
    {
        var result = await Update(new RolePermissionChange(UserRole.Manager, Permission.RefundPayments, false));

        result.IsSuccess.Should().BeTrue();
        var choice = _choices.Items.Should().ContainSingle().Which;
        choice.Role.Should().Be(UserRole.Manager);
        choice.Permission.Should().Be(Permission.RefundPayments);
        choice.IsGranted.Should().BeFalse();
    }

    [Fact]
    public async Task Update_ChoiceEqualToTheDefault_KeepsNothing()
    {
        var result = await Update(new RolePermissionChange(UserRole.Manager, Permission.RefundPayments, true));

        result.IsSuccess.Should().BeTrue();
        _choices.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Update_BackToTheDefault_RemovesTheEarlierChoice()
    {
        _choices.With(UserRole.Manager, Permission.RefundPayments, false);

        await Update(new RolePermissionChange(UserRole.Manager, Permission.RefundPayments, true));

        _choices.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Update_PermissionNotApplicableToTheRole_ReturnsNotApplicable()
    {
        var result = await Update(new RolePermissionChange(UserRole.Student, Permission.RefundPayments, true));

        result.Error.Should().Be(DomainErrors.RolePermission.NotApplicable);
        _choices.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_WithAChoice_ShowsTheCurrentValueAndTheDefault()
    {
        _choices.With(UserRole.TheoryInstructor, Permission.ViewStudentContacts, false);

        var result = await Get();

        var permissions = result.Value.Permissions;
        permissions.Select(setting => setting.Permission).Should().Equal(Enum.GetValues<Permission>());
        var contacts = permissions[0];
        contacts.Area.Should().Be(PermissionArea.Students);
        contacts.Roles.Should().Equal(
            new RolePermissionValue(UserRole.DrivingInstructor, true, true),
            new RolePermissionValue(UserRole.TheoryInstructor, false, true));
    }
}
