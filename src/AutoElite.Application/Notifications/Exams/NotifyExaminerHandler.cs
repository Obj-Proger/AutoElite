using AutoElite.Application.Common.Events;
using AutoElite.Application.Common.Localization;
using AutoElite.Application.StudyGroups;

namespace AutoElite.Application.Notifications.Exams;

/// <summary>
/// Tells an instructor that they conduct an exam, and that such an exam was moved or cancelled. The responsible theory
/// instructor of the group, who moves and cancels its exams, is not told of their own changes.
/// </summary>
internal sealed class NotifyExaminerHandler(
    IRepository<Exam> examRepository, IStudyGroupRepository groupRepository, LocalTimes localTimes, Notifier notifier)
    : IDomainEventHandler<ExaminerAssignedDomainEvent>,
        IDomainEventHandler<ExamRescheduledDomainEvent>,
        IDomainEventHandler<ExamCancelledDomainEvent>
{
    /// <inheritdoc />
    public Task Handle(ExaminerAssignedDomainEvent domainEvent, CancellationToken cancellationToken) =>
        domainEvent.ExaminerId == domainEvent.AssignedByUserId
            ? Task.CompletedTask
            : NotifyAsync(domainEvent.ExamId, NotificationTexts.ExaminerAssigned, domainEvent.OccurredOnUtc, isOwnChange: false, cancellationToken);

    /// <inheritdoc />
    public Task Handle(ExamRescheduledDomainEvent domainEvent, CancellationToken cancellationToken) =>
        NotifyAsync(domainEvent.ExamId, NotificationTexts.ExamRescheduled, domainEvent.OccurredOnUtc, isOwnChange: true, cancellationToken);

    /// <inheritdoc />
    public Task Handle(ExamCancelledDomainEvent domainEvent, CancellationToken cancellationToken) =>
        NotifyAsync(domainEvent.ExamId, NotificationTexts.ExamCancelled, domainEvent.OccurredOnUtc, isOwnChange: true, cancellationToken);

    private async Task NotifyAsync(
        Guid examId, string textName, DateTime utcNow, bool isOwnChange, CancellationToken cancellationToken)
    {
        if (await examRepository.GetByIdAsync(examId, cancellationToken) is not { ExaminerId: { } examinerId } exam
            || await groupRepository.GetByIdAsync(exam.GroupId, cancellationToken) is not { } group
            || (isOwnChange && examinerId == group.TheoryInstructorId))
            return;

        var localTime = await localTimes.ToLocalAsync(exam.ScheduledAtUtc, group.BranchId, cancellationToken);
        await notifier.NotifyAsync(
            examinerId, NotificationType.ExamChanged, EntityReference.Create(EntityKind.Exam, exam.Id).Value, textName, utcNow,
            cancellationToken, NotificationTexts.Term(exam.Kind), group.Name, localTime, exam.CancellationReason);
    }
}
