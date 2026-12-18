using AutoElite.Application.Common.Events;
using AutoElite.Application.Contracts;

namespace AutoElite.Application.StudentPaths.Events;

/// <summary>
/// Works the stage of a contract out again after a fact of the training changed elsewhere and was saved: an exam result
/// recorded or corrected, a driving lesson completed, a payment confirmed or refunded, a practice test finished, the
/// student moved between groups, the contract closed.
/// </summary>
/// <remarks>
/// Facts that change with time alone, such as a part of the schedule becoming overdue, and the attendance of theory
/// lessons, are picked up by the recurring refresh of all stages.
/// </remarks>
internal sealed class RefreshStageWhenTrainingChangesHandler(IContractRepository contractRepository, StudentPaths paths) :
    IDomainEventHandler<ExamResultRecordedDomainEvent>,
    IDomainEventHandler<DrivingLessonCompletedDomainEvent>,
    IDomainEventHandler<PaymentConfirmedDomainEvent>,
    IDomainEventHandler<PaymentRefundedDomainEvent>,
    IDomainEventHandler<TestSessionFinishedDomainEvent>,
    IDomainEventHandler<StudentEnrolledDomainEvent>,
    IDomainEventHandler<StudentWithdrawnDomainEvent>,
    IDomainEventHandler<ContractClosedDomainEvent>
{
    /// <inheritdoc />
    public Task Handle(ExamResultRecordedDomainEvent domainEvent, CancellationToken cancellationToken) =>
        RefreshAsync(domainEvent.ContractId, cancellationToken);

    /// <inheritdoc />
    public async Task Handle(DrivingLessonCompletedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        foreach (var contract in await contractRepository.GetOpenOfStudentAsync(domainEvent.StudentId, cancellationToken))
            await paths.RefreshAsync(contract, cancellationToken);
    }

    /// <inheritdoc />
    public Task Handle(PaymentConfirmedDomainEvent domainEvent, CancellationToken cancellationToken) =>
        RefreshAsync(domainEvent.ContractId, cancellationToken);

    /// <inheritdoc />
    public Task Handle(PaymentRefundedDomainEvent domainEvent, CancellationToken cancellationToken) =>
        RefreshAsync(domainEvent.ContractId, cancellationToken);

    /// <inheritdoc />
    public Task Handle(TestSessionFinishedDomainEvent domainEvent, CancellationToken cancellationToken) =>
        RefreshAsync(domainEvent.ContractId, cancellationToken);

    /// <inheritdoc />
    public Task Handle(StudentEnrolledDomainEvent domainEvent, CancellationToken cancellationToken) =>
        RefreshAsync(domainEvent.ContractId, cancellationToken);

    /// <inheritdoc />
    public Task Handle(StudentWithdrawnDomainEvent domainEvent, CancellationToken cancellationToken) =>
        RefreshAsync(domainEvent.ContractId, cancellationToken);

    /// <inheritdoc />
    public Task Handle(ContractClosedDomainEvent domainEvent, CancellationToken cancellationToken) =>
        RefreshAsync(domainEvent.ContractId, cancellationToken);

    private async Task RefreshAsync(Guid contractId, CancellationToken cancellationToken)
    {
        if (await contractRepository.GetByIdAsync(contractId, cancellationToken) is { } contract)
            await paths.RefreshAsync(contract, cancellationToken);
    }
}
