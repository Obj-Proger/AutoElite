using static AutoElite.Domain.Tests.Entities.ContractFixture35;

namespace AutoElite.Domain.Tests.Entities;

/// <summary>Tests of the way to the licence on a contract: admission by hand, the certificate and the stage.</summary>
public class ContractPathTests
{
    private static readonly DateOnly _issuedOn = new(2026, 7, 1);

    [Fact]
    public void AdmitManually_KeepsWhoAndWhy_AndCanBeRevoked()
    {
        var contract = NewContract();

        contract.AdmitManually("  Will drive the last hours before the exam ", ManagerId, Now).IsSuccess.Should().BeTrue();

        contract.IsManuallyAdmitted.Should().BeTrue();
        contract.ManualAdmissionReason.Should().Be("Will drive the last hours before the exam");
        contract.ManuallyAdmittedBy.Should().Be(ManagerId);
        contract.AdmitManually("Again", ManagerId, Now).Error.Should().Be(DomainErrors.Contract.AlreadyAdmittedManually);

        contract.RevokeManualAdmission().IsSuccess.Should().BeTrue();
        contract.IsManuallyAdmitted.Should().BeFalse();
        contract.RevokeManualAdmission().Error.Should().Be(DomainErrors.Contract.NotAdmittedManually);
    }

    [Fact]
    public void AdmitManually_NoReason_Fails()
    {
        NewContract().AdmitManually(" ", ManagerId, Now).Error.Should().Be(DomainErrors.Contract.AdmissionReasonEmpty);
    }

    [Fact]
    public void IssueCertificate_OnCertificateMode_CompletesThePaidContract()
    {
        var contract = NewContract();
        ConfirmedPayment(contract, contract.Price.Amount);

        var result = contract.IssueCertificate(" 000124 ", _issuedOn, true, ContractCompletionMode.OnCertificate, ManagerId, _issuedOn, Now);

        result.IsSuccess.Should().BeTrue();
        contract.CertificateNumber.Should().Be("000124");
        contract.CertificateIssuedOn.Should().Be(_issuedOn);
        contract.Status.Should().Be(ContractStatus.Completed);
        contract.ClosedOn.Should().Be(_issuedOn);
    }

    [Fact]
    public void IssueCertificate_OnCertificateModeWithDebt_FailsAndChangesNothing()
    {
        var contract = NewContract();

        var result = contract.IssueCertificate("000124", _issuedOn, true, ContractCompletionMode.OnCertificate, ManagerId, _issuedOn, Now);

        result.Error.Should().Be(DomainErrors.Contract.OutstandingDebt);
        contract.HasCertificate.Should().BeFalse();
        contract.Status.Should().Be(ContractStatus.Active);
    }

    [Fact]
    public void IssueCertificate_ManualMode_KeepsTheContractActive()
    {
        var contract = NewContract();

        contract.IssueCertificate("000124", _issuedOn, true, ContractCompletionMode.Manual, ManagerId, _issuedOn, Now).IsSuccess.Should().BeTrue();

        contract.Status.Should().Be(ContractStatus.Active);
        contract.IssueCertificate("000125", _issuedOn, true, ContractCompletionMode.Manual, ManagerId, _issuedOn, Now)
            .Error.Should().Be(DomainErrors.Contract.CertificateAlreadyIssued);
    }

    [Fact]
    public void IssueCertificate_InternalExamNotPassedOrBadDay_Fails()
    {
        var contract = NewContract();

        contract.IssueCertificate("1", _issuedOn, false, ContractCompletionMode.Manual, ManagerId, _issuedOn, Now)
            .Error.Should().Be(DomainErrors.Contract.InternalExamNotPassed);
        contract.IssueCertificate("1", Start.AddDays(-1), true, ContractCompletionMode.Manual, ManagerId, _issuedOn, Now)
            .Error.Should().Be(DomainErrors.Contract.CertificateDateOutOfRange);
        contract.IssueCertificate("1", _issuedOn.AddDays(1), true, ContractCompletionMode.Manual, ManagerId, _issuedOn, Now)
            .Error.Should().Be(DomainErrors.Contract.CertificateDateOutOfRange);
    }

    [Fact]
    public void CorrectCertificate_ChangesNumberAndDay()
    {
        var contract = NewContract();
        contract.CorrectCertificate("1", _issuedOn, _issuedOn).Error.Should().Be(DomainErrors.Contract.NoCertificate);
        contract.IssueCertificate("000124", _issuedOn, true, ContractCompletionMode.Manual, ManagerId, _issuedOn, Now);

        contract.CorrectCertificate("000125", _issuedOn.AddDays(-1), _issuedOn).IsSuccess.Should().BeTrue();

        contract.CertificateNumber.Should().Be("000125");
        contract.CertificateIssuedOn.Should().Be(_issuedOn.AddDays(-1));
    }

    [Fact]
    public void ApplyStage_Changes_RaisesEventAndKeepsTheFirstDayOfAdmission()
    {
        var contract = NewContract();
        contract.ClearDomainEvents();

        contract.ApplyStage(StudentStage.Admitted, true, Today, Now).Should().BeTrue();
        contract.ApplyStage(StudentStage.InternalExam, true, Today.AddDays(5), Now).Should().BeTrue();

        contract.Stage.Should().Be(StudentStage.InternalExam);
        contract.AdmittedOn.Should().Be(Today);
        contract.DomainEvents.OfType<StudentStageChangedDomainEvent>().Select(change => change.Stage)
            .Should().Equal(StudentStage.Admitted, StudentStage.InternalExam);

        contract.ApplyStage(StudentStage.InternalExam, true, Today.AddDays(6), Now).Should().BeFalse();
        contract.ApplyStage(StudentStage.Learning, false, Today.AddDays(7), Now).Should().BeTrue();
        contract.AdmittedOn.Should().BeNull();
    }

    [Fact]
    public void Terminate_MovesToTheTerminatedStage()
    {
        var contract = NewContract();

        contract.Terminate("Moved away", Today, Now);

        contract.Stage.Should().Be(StudentStage.Terminated);
        contract.ApplyStage(StudentStage.Admitted, true, Today, Now).Should().BeFalse();
        contract.Stage.Should().Be(StudentStage.Terminated);
    }

    [Fact]
    public void OverdueOn_WithoutSchedule_WholeDebtFromTheStart()
    {
        var contract = NewContract(price: 60000m);
        ConfirmedPayment(contract, 20000m);

        var overdue = contract.OverdueOn(Start.AddDays(10));

        overdue.IsOverdue.Should().BeTrue();
        overdue.Amount.Should().Be(Of(40000m));
        overdue.Days.Should().Be(10);
    }

    [Fact]
    public void OverdueOn_WithSchedule_OnlyThePartsPastTheirDay()
    {
        var contract = NewContract(price: 60000m);
        contract.SetSchedule([new PlannedInstallment(Start, Of(20000m)), new PlannedInstallment(Start.AddMonths(1), Of(40000m))]);
        ConfirmedPayment(contract, 15000m);

        var overdue = contract.OverdueOn(Start.AddDays(3));

        overdue.Amount.Should().Be(Of(5000m));
        overdue.Days.Should().Be(3);
        contract.OverdueOn(Start.AddMonths(1).AddDays(1)).Amount.Should().Be(Of(45000m));
    }
}
