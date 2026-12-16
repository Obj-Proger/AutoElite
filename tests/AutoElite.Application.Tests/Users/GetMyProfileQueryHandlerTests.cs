using AutoElite.Application.SignatureAgreements;
using AutoElite.Application.Users;
using AutoElite.Application.Users.GetMyProfile;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Users;

public class GetMyProfileQueryHandlerTests
{
    private readonly FakeUserQueries _queries = new();
    private readonly FakeRolePermissionRepository _choices = new();
    private readonly FakeSignatureAgreementRepository _agreements = new();

    private Task<Result<UserProfile>> Handle(Guid userId) =>
        new GetMyProfileQueryHandler(
                _queries,
                new FakeCurrentUser { UserId = userId },
                _choices.For(new FakeCurrentUser()),
                new SignatureAgreementStatuses(_agreements))
            .Handle(new GetMyProfileQuery(), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Handle_ExistingUser_ReturnsTheCallersProfile()
    {
        var profile = new UserProfile(
            Guid.CreateVersion7(), "Ivanov", "Ivan", null, "ivan@example.com", null, null, null, null, false, [],
            Language.Russian, [UserRole.Student], []);
        _queries.Seed(profile);

        var result = await Handle(profile.Id);

        result.Value.Should().BeEquivalentTo(profile);
    }

    [Fact]
    public async Task Handle_Manager_ListsThePermissionsTheSchoolAllowsManagers()
    {
        _choices.With(UserRole.Manager, Permission.RefundPayments, false);
        var profile = new UserProfile(
            Guid.CreateVersion7(), "Petrova", "Anna", null, "anna@example.com", null, null, null, null, true, [],
            Language.Russian, [UserRole.Manager], []);
        _queries.Seed(profile);

        var result = await Handle(profile.Id);

        result.Value.Permissions.Should().Contain(Permission.CancelPayments).And.NotContain(Permission.RefundPayments)
            .And.NotContain(Permission.ViewStudentContacts);
    }

    [Fact]
    public async Task Handle_UserMissing_ReturnsUserNotFound()
    {
        var result = await Handle(Guid.CreateVersion7());

        result.Error.Should().Be(ApplicationErrors.NotFound<User>());
    }
}
