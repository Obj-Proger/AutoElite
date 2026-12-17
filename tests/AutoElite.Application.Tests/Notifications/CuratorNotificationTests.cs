using AutoElite.Application.Notifications.Contracts;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;

namespace AutoElite.Application.Tests.Notifications;

/// <summary>The notifications of a student handed over to another manager.</summary>
public class CuratorNotificationTests
{
    private readonly NotificationFixture _fixture = new();

    private Task Assigned(ContractCuratorAssignedDomainEvent domainEvent) =>
        new NotifyWhenCuratorAssignedHandler(_fixture.Users, _fixture.CreateNotifier())
            .Handle(domainEvent, TestContext.Current.CancellationToken);

    [Fact]
    public async Task CuratorAssigned_HandOver_TellsTheNewCuratorAndTheStudent()
    {
        var previous = _fixture.SeedManager("previous@example.com", _fixture.Branch.Id);
        var curator = _fixture.SeedManager("curator@example.com", _fixture.Branch.Id);
        var student = _fixture.SeedUser("student@example.com", _fixture.Branch.Id, firstName: "Olga");
        var contractId = Guid.CreateVersion7();

        await Assigned(new ContractCuratorAssignedDomainEvent(contractId, student.Id, curator.Id, previous.Id, null, TestData.Now));

        var toCurator = _fixture.Of(curator.Id).Should().ContainSingle().Which;
        toCurator.Type.Should().Be(NotificationType.StudentHandedOver);
        toCurator.Body.Should().Be($"Теперь вы куратор ученика: {student.FullName}.");
        toCurator.Subject.Should().Be(EntityReference.Create(EntityKind.Contract, contractId).Value);
        var toStudent = _fixture.Of(student.Id).Should().ContainSingle().Which;
        toStudent.Type.Should().Be(NotificationType.CuratorChanged);
        toStudent.Body.Should().Contain(curator.FullName.ToString());
        _fixture.Of(previous.Id).Should().BeEmpty();
    }

    [Fact]
    public async Task CuratorAssigned_FirstCuratorTakingTheStudentThemselves_TellsNobody()
    {
        var curator = _fixture.SeedManager("curator@example.com", _fixture.Branch.Id);
        var student = _fixture.SeedUser("student@example.com", _fixture.Branch.Id);

        await Assigned(new ContractCuratorAssignedDomainEvent(
            Guid.CreateVersion7(), student.Id, curator.Id, null, curator.Id, TestData.Now));

        _fixture.Notifications.Items.Should().BeEmpty();
    }
}
