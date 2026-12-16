using AutoElite.Application.AccessLog;
using AutoElite.Application.Common.Pagination;
using AutoElite.Application.Users.Authentication;
using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Authentication;
using Microsoft.Extensions.DependencyInjection;

namespace AutoElite.Infrastructure.Tests.AccessLog;

public sealed class AccessLogTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private readonly string _marker = Guid.NewGuid().ToString("N")[..12];

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private User NewUser(string lastName, string firstName = "Анна", string? middleName = "Викторовна") =>
        User.Create(
                FullName.Create(lastName + _marker, firstName, middleName).Value,
                Email.Create($"{Guid.NewGuid():N}@example.com").Value,
                null,
                null,
                FixedClock.Default.UtcNow,
                Language.Russian)
            .Value;

    private async Task SaveAsync(params object[] records)
    {
        await using var context = database.CreateContext();
        context.AddRange(records);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
    }

    /// <summary>Records an action of the member of staff, as the pipeline does after a request.</summary>
    private async Task RecordAsync(User staff, PersonalDataAction action, Guid? recordId, Guid? sessionId = null, string? details = null)
    {
        var caller = new TestCurrentUser { UserId = staff.Id, SessionId = sessionId, Roles = new HashSet<UserRole> { UserRole.Manager } };
        await using var services = database.CreateServices(
            caller, services => services.AddScoped<IClientContext>(_ => new BrowserClient()));
        await using var scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IAccessLog>().RecordAsync(action, recordId, details, CancellationToken);
    }

    private async Task<IReadOnlyList<AccessLogEntry>> ReadAsync(AccessLogFilter filter)
    {
        await using var services = database.CreateServices();
        await using var scope = services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IAccessLogQueries>().GetAllAsync(filter, 100, CancellationToken);
    }

    [Fact]
    public async Task Record_ViewOfAStudent_IsReadWithTheNamesRolesAddressAndBrowser()
    {
        var manager = NewUser("Петрова");
        var student = NewUser("Иванов", "Иван", null);
        await SaveAsync(manager, student, UserRoleAssignment.Create(manager.Id, UserRole.Manager).Value);

        await RecordAsync(manager, PersonalDataAction.ViewStudentCard, student.Id);

        var entry = (await ReadAsync(new AccessLogFilter(null, null, manager.Id, null, null))).Single();
        entry.UserName.Should().Be($"Петрова{_marker} А. В.");
        entry.UserRoles.Should().Equal(UserRole.Manager);
        entry.Action.Should().Be(PersonalDataAction.ViewStudentCard);
        entry.SubjectUserId.Should().Be(student.Id);
        entry.SubjectLeadId.Should().BeNull();
        entry.SubjectName.Should().Be($"Иванов{_marker} Иван");
        entry.Address.Should().Be("198.51.100.4");
        entry.DeviceName.Should().Be("Firefox · Linux");
    }

    [Fact]
    public async Task Record_OwnCard_IsNotLogged()
    {
        var manager = NewUser("Сидорова");
        await SaveAsync(manager);

        await RecordAsync(manager, PersonalDataAction.ViewUserCard, manager.Id);

        (await ReadAsync(new AccessLogFilter(null, null, manager.Id, null, null))).Should().BeEmpty();
    }

    [Fact]
    public async Task Record_ExportWithASession_KeepsTheDetailsAndTheDeviceOfTheSession()
    {
        var manager = NewUser("Кузнецова");
        await SaveAsync(manager);
        var sessionId = Guid.CreateVersion7();
        await using (var context = database.CreateContext())
        {
            await new RefreshTokenStore(context).IssueAsync(
                new RefreshTokenSession(manager.Id, sessionId, FixedClock.Default.UtcNow, "Pixel 8", null),
                FixedClock.Default.UtcNow,
                TimeSpan.FromDays(30),
                CancellationToken);
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await RecordAsync(manager, PersonalDataAction.ExportReport, Guid.CreateVersion7(), sessionId, "Payments.Xlsx");

        var entry = (await ReadAsync(new AccessLogFilter(null, null, manager.Id, null, null))).Single();
        entry.Details.Should().Be("Payments.Xlsx");
        entry.SubjectUserId.Should().BeNull();
        entry.DeviceName.Should().Be("Pixel 8");
    }

    [Fact]
    public async Task Read_FiltersByKindSubjectAndPeriodAndPages()
    {
        var manager = NewUser("Морозова");
        var student = NewUser("Смирнов", "Пётр", null);
        var other = NewUser("Волков", "Олег", null);
        await SaveAsync(manager, student, other);
        var before = DateTime.UtcNow.AddSeconds(-1);

        await RecordAsync(manager, PersonalDataAction.ViewStudentCard, student.Id);
        await RecordAsync(manager, PersonalDataAction.ChangeUser, student.Id);
        await RecordAsync(manager, PersonalDataAction.ViewUserCard, other.Id);

        (await ReadAsync(new AccessLogFilter(null, null, manager.Id, PersonalDataAccessKind.Change, null)))
            .Select(entry => entry.Action).Should().Equal(PersonalDataAction.ChangeUser);
        (await ReadAsync(new AccessLogFilter(null, null, null, null, student.Id)))
            .Select(entry => entry.Action).Should().Equal(PersonalDataAction.ChangeUser, PersonalDataAction.ViewStudentCard);
        (await ReadAsync(new AccessLogFilter(before, DateTime.UtcNow.AddMinutes(1), manager.Id, null, null))).Should().HaveCount(3);
        (await ReadAsync(new AccessLogFilter(null, before, manager.Id, null, null))).Should().BeEmpty();

        await using var services = database.CreateServices();
        await using var scope = services.CreateAsyncScope();
        var page = await scope.ServiceProvider.GetRequiredService<IAccessLogQueries>().GetPageAsync(
            new AccessLogFilter(null, null, manager.Id, null, null), new PageRequest(1, 2), CancellationToken);
        page.Items.Should().HaveCount(2);
        page.TotalCount.Should().Be(3);
    }

    private sealed class BrowserClient : IClientContext
    {
        public string? Address => "198.51.100.4";

        public string? UserAgent => "Mozilla/5.0 (X11; Linux x86_64; rv:133.0) Gecko/20100101 Firefox/133.0";
    }
}
