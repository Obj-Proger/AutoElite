using static AutoElite.Domain.Tests.Entities.ContractFixture35;

namespace AutoElite.Domain.Tests.Entities;

/// <summary>Tests of the attempts at the exam in the traffic police.</summary>
public class StateExamAttemptTests
{
    private static readonly Guid _studentUserId = new("44444444-4444-4444-4444-444444444444");

    private static StateExamDetails Details(
        ExamKind part = ExamKind.Practice, StateExamOutcome outcome = StateExamOutcome.Failed, int daysAgo = 3, int? score = 9) =>
        new(part, outcome, Today.AddDays(-daysAgo), new TimeOnly(9, 0), score, " MREO 3 ");

    [Fact]
    public void Record_ByStaff_CountsAtOnce()
    {
        var contract = NewContract();

        var attempt = StateExamAttempt.Record(contract, Details(), ManagerId, false, Today, Now).Value;

        attempt.ContractId.Should().Be(contract.Id);
        attempt.StudentId.Should().Be(contract.StudentId);
        attempt.Part.Should().Be(ExamKind.Practice);
        attempt.Score.Should().Be(9);
        attempt.Office.Should().Be("MREO 3");
        attempt.IsConfirmed.Should().BeTrue();
        attempt.ConfirmedBy.Should().Be(ManagerId);
        attempt.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Record_ByStudent_WaitsForConfirmationAndTellsTheCurator()
    {
        var attempt = StateExamAttempt.Record(NewContract(), Details(), _studentUserId, true, Today, Now).Value;

        attempt.IsConfirmed.Should().BeFalse();
        attempt.ReportedByStudent.Should().BeTrue();
        attempt.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<StateExamReportedDomainEvent>();

        attempt.ConfirmReport(ManagerId, Now).IsSuccess.Should().BeTrue();
        attempt.ConfirmedBy.Should().Be(ManagerId);
        attempt.ConfirmReport(ManagerId, Now).Error.Should().Be(DomainErrors.StateExamAttempt.AlreadyConfirmed);
    }

    [Fact]
    public void Update_ByStudentAfterConfirmation_Fails_ByStaffConfirms()
    {
        var attempt = StateExamAttempt.Record(NewContract(), Details(), _studentUserId, true, Today, Now).Value;

        attempt.Update(Details(outcome: StateExamOutcome.Passed, score: 2), _studentUserId, true, Today, Now).IsSuccess.Should().BeTrue();
        attempt.IsConfirmed.Should().BeFalse();

        attempt.Update(Details(outcome: StateExamOutcome.Passed, score: 0), ManagerId, false, Today, Now).IsSuccess.Should().BeTrue();
        attempt.IsConfirmed.Should().BeTrue();
        attempt.Update(Details(), _studentUserId, true, Today, Now).Error.Should().Be(DomainErrors.StateExamAttempt.AlreadyConfirmed);
    }

    [Fact]
    public void Record_PlannedInTheFuture_Allowed_TakenInTheFuture_Fails()
    {
        var contract = NewContract();

        StateExamAttempt.Record(contract, Details(outcome: StateExamOutcome.Planned, daysAgo: -7, score: null), ManagerId, false, Today, Now)
            .IsSuccess.Should().BeTrue();
        StateExamAttempt.Record(contract, Details(daysAgo: -7), ManagerId, false, Today, Now)
            .Error.Should().Be(DomainErrors.StateExamAttempt.TakenInFuture);
    }

    [Theory]
    [InlineData(ExamKind.Practice, StateExamOutcome.Failed, 100)]
    [InlineData(ExamKind.Theory, StateExamOutcome.Failed, 31)]
    [InlineData(ExamKind.Practice, StateExamOutcome.Planned, 1)]
    [InlineData(ExamKind.Practice, StateExamOutcome.NoShow, 0)]
    [InlineData(ExamKind.Practice, StateExamOutcome.Passed, -1)]
    public void Record_ScoreOutOfRangeOrForAnAttemptNotTaken_Fails(ExamKind part, StateExamOutcome outcome, int score)
    {
        StateExamAttempt.Record(NewContract(), Details(part, outcome, 3, score), ManagerId, false, Today, Now)
            .Error.Should().Be(DomainErrors.StateExamAttempt.ScoreOutOfRange);
    }

    [Fact]
    public void Record_UnderTheIdentifierOfTheClient_KeepsIt_EmptyOneFails()
    {
        var id = Guid.CreateVersion7();

        StateExamAttempt.Record(NewContract(), Details(), ManagerId, false, Today, Now, id).Value.Id.Should().Be(id);
        StateExamAttempt.Record(NewContract(), Details(), ManagerId, false, Today, Now, Guid.Empty)
            .Error.Should().Be(DomainErrors.StateExamAttempt.IdEmpty);
    }

    [Fact]
    public void Record_TerminatedContract_Fails()
    {
        var contract = NewContract();
        contract.Terminate("Moved away", Today, Now);

        StateExamAttempt.Record(contract, Details(), ManagerId, false, Today, Now)
            .Error.Should().Be(DomainErrors.StateExamAttempt.ContractTerminated);
    }
}
