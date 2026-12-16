using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AutoElite.Infrastructure.Tests.Persistence;

public sealed class RolePermissionPersistenceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Save_Choice_IsLoadedWithTheOthersAndRemovedAgain()
    {
        var choice = RolePermission.Create(UserRole.TheoryInstructor, Permission.ViewStudentContacts, false).Value;
        await using (var context = database.CreateContext(TestCurrentUser.Administrator()))
        {
            new RolePermissionRepository(context).Add(choice);
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await using (var context = database.CreateContext())
        {
            var repository = new RolePermissionRepository(context);
            var loaded = (await repository.GetAllAsync(CancellationToken)).Single(item => item.Id == choice.Id);
            loaded.Role.Should().Be(UserRole.TheoryInstructor);
            loaded.Permission.Should().Be(Permission.ViewStudentContacts);
            loaded.IsGranted.Should().BeFalse();

            repository.Remove(loaded);
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await using (var context = database.CreateContext())
        {
            (await new RolePermissionRepository(context).GetAllAsync(CancellationToken))
                .Should().NotContain(item => item.Id == choice.Id);
        }
    }

    [Fact]
    public async Task Save_SecondChoiceForTheSamePair_IsRejectedByTheUniqueIndex()
    {
        await using var context = database.CreateContext();
        var repository = new RolePermissionRepository(context);
        repository.Add(RolePermission.Create(UserRole.DrivingInstructor, Permission.ViewStudentContacts, false).Value);
        repository.Add(RolePermission.Create(UserRole.DrivingInstructor, Permission.ViewStudentContacts, true).Value);

        var act = () => context.SaveChangesAsync(CancellationToken);

        await act.Should().ThrowAsync<DbUpdateException>();
    }
}
