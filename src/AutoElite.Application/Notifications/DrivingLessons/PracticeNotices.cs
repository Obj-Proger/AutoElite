using AutoElite.Application.Common.Events;
using AutoElite.Application.Common.Localization;
using AutoElite.Application.Contracts;
using AutoElite.Application.Users;

namespace AutoElite.Application.Notifications.DrivingLessons;

/// <summary>
/// Tells everybody but the one who did it that the own instructor of a student changed: the student, the new and the
/// previous instructor and the curator of the student.
/// </summary>
internal sealed class NotifyWhenOwnInstructorChangedHandler(
    IContractRepository contractRepository, IUserRepository userRepository, Notifier notifier)
    : IDomainEventHandler<OwnInstructorChangedDomainEvent>
{
    /// <inheritdoc />
    public async Task Handle(OwnInstructorChangedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdAsync(domainEvent.ContractId, cancellationToken);
        var student = await userRepository.GetByIdAsync(domainEvent.StudentId, cancellationToken);
        if (contract is null || student is null)
            return;

        var instructor = domainEvent.InstructorId is { } instructorId
            ? await userRepository.GetByIdAsync(instructorId, cancellationToken)
            : null;
        var studentName = student.FullName.ToString();

        if (instructor is not null)
        {
            await NotifyAsync(student.Id, NotificationTexts.OwnInstructorChosen, instructor.FullName.ToString());
            await NotifyAsync(instructor.Id, NotificationTexts.OwnStudentAssigned, studentName);
            await NotifyAsync(
                contract.CuratorId, NotificationTexts.StudentInstructorChanged, studentName, instructor.FullName.ToString());
        }
        else
        {
            await NotifyAsync(student.Id, NotificationTexts.OwnInstructorReleased, domainEvent.Reason);
            await NotifyAsync(contract.CuratorId, NotificationTexts.StudentInstructorReleased, studentName, domainEvent.Reason);
        }

        if (domainEvent.Reason is { } reason)
            await NotifyAsync(domainEvent.PreviousInstructorId, NotificationTexts.OwnStudentLeftWithReason, studentName, reason);
        else
            await NotifyAsync(domainEvent.PreviousInstructorId, NotificationTexts.OwnStudentLeft, studentName);

        async Task NotifyAsync(Guid? recipientId, string text, params object?[] arguments)
        {
            if (recipientId is not { } id || id == domainEvent.ChangedByUserId)
                return;

            await notifier.NotifyAsync(
                id,
                NotificationType.OwnInstructorChanged,
                EntityReference.Create(EntityKind.Contract, domainEvent.ContractId).Value,
                text,
                domainEvent.OccurredOnUtc,
                cancellationToken,
                arguments);
        }
    }
}

/// <summary>Tells a student of the waiting list that a window is held for them or was opened to everybody.</summary>
internal sealed class NotifyStudentWhenDrivingWindowOfferedHandler(
    IContractRepository contractRepository, IUserRepository userRepository, LocalTimes localTimes, Notifier notifier)
    : IDomainEventHandler<DrivingWindowOfferedDomainEvent>
{
    /// <inheritdoc />
    public async Task Handle(DrivingWindowOfferedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdAsync(domainEvent.ContractId, cancellationToken);
        var instructor = await userRepository.GetByIdAsync(domainEvent.InstructorId, cancellationToken);
        if (contract is null || instructor is null)
            return;

        var localStart = await localTimes.ToLocalAsync(domainEvent.StartUtc, contract.BranchId, cancellationToken);
        object?[] arguments = [localStart, instructor.FullName.ToString()];
        if (domainEvent.HeldUntilUtc is { } heldUntil)
            arguments = [.. arguments, await localTimes.ToLocalAsync(heldUntil, contract.BranchId, cancellationToken)];

        await notifier.NotifyAsync(
            domainEvent.StudentId,
            NotificationType.DrivingWindowOffered,
            EntityReference.Create(EntityKind.DrivingSlot, domainEvent.SlotId).Value,
            domainEvent.HeldUntilUtc is null ? NotificationTexts.DrivingWindowForAll : NotificationTexts.DrivingWindowHeld,
            domainEvent.OccurredOnUtc,
            cancellationToken,
            arguments);
    }
}

/// <summary>Tells the student and the instructors, but the one who did it, that a booked lesson moved.</summary>
internal sealed class NotifyWhenDrivingLessonMovedHandler(
    DrivingSlots.IDrivingSlotRepository slotRepository,
    IContractRepository contractRepository,
    IUserRepository userRepository,
    LocalTimes localTimes,
    Notifier notifier) : IDomainEventHandler<DrivingLessonMovedDomainEvent>
{
    /// <inheritdoc />
    public async Task Handle(DrivingLessonMovedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var slot = await slotRepository.GetByIdAsync(domainEvent.SlotId, cancellationToken);
        var booking = slot?.Bookings.LastOrDefault(item => item.StudentId == domainEvent.StudentId);
        var contract = booking is null ? null : await contractRepository.GetByIdAsync(booking.ContractId, cancellationToken);
        var student = await userRepository.GetByIdAsync(domainEvent.StudentId, cancellationToken);
        var instructor = await userRepository.GetByIdAsync(domainEvent.InstructorId, cancellationToken);
        if (student is null || instructor is null)
            return;

        var previousStart = await localTimes.ToLocalAsync(domainEvent.PreviousStartUtc, contract?.BranchId, cancellationToken);
        var start = await localTimes.ToLocalAsync(domainEvent.StartUtc, contract?.BranchId, cancellationToken);
        var subject = EntityReference.Create(EntityKind.DrivingSlot, domainEvent.SlotId).Value;
        await notifier.NotifyAsync(
            student.Id, NotificationType.DrivingLessonMoved, subject, NotificationTexts.DrivingLessonMoved,
            domainEvent.OccurredOnUtc, cancellationToken, previousStart, start, instructor.FullName.ToString());

        Guid[] instructors = [domainEvent.InstructorId, domainEvent.PreviousInstructorId];
        await notifier.NotifyAllAsync(
            instructors.Where(id => id != domainEvent.MovedByUserId),
            NotificationType.DrivingLessonMoved,
            subject,
            NotificationTexts.DrivingLessonMovedInstructor,
            domainEvent.OccurredOnUtc,
            cancellationToken,
            student.FullName.ToString(),
            previousStart,
            start,
            instructor.FullName.ToString());
    }
}

/// <summary>Tells the student what followed a missed lesson, unless nothing did.</summary>
internal sealed class NotifyStudentWhenDrivingLessonMissedHandler(DrivingLessonReader lessonReader, Notifier notifier)
    : IDomainEventHandler<DrivingLessonMissedDomainEvent>
{
    /// <inheritdoc />
    public async Task Handle(DrivingLessonMissedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        if (domainEvent is { BurnedHours: null, ChargedService: null })
            return;

        var lesson = await lessonReader.LoadAsync(domainEvent.SlotId, domainEvent.BookingId, cancellationToken);
        if (lesson is null)
            return;

        await notifier.NotifyAsync(
            domainEvent.StudentId,
            NotificationType.DrivingLessonMissed,
            lesson.Subject,
            domainEvent.BurnedHours is null ? NotificationTexts.MissedLessonCharged : NotificationTexts.MissedLessonBurned,
            domainEvent.OccurredOnUtc,
            cancellationToken,
            lesson.LocalStart,
            domainEvent.BurnedHours is { } hours ? hours : domainEvent.ChargedService);
    }
}

/// <summary>Tells the student that the school took back what followed a missed lesson.</summary>
internal sealed class NotifyStudentWhenMissedLessonForgivenHandler(DrivingLessonReader lessonReader, Notifier notifier)
    : IDomainEventHandler<MissedLessonForgivenDomainEvent>
{
    /// <inheritdoc />
    public async Task Handle(MissedLessonForgivenDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var lesson = await lessonReader.LoadAsync(domainEvent.SlotId, domainEvent.BookingId, cancellationToken);
        if (lesson is null)
            return;

        await notifier.NotifyAsync(
            domainEvent.StudentId,
            NotificationType.DrivingLessonMissed,
            lesson.Subject,
            domainEvent.ReturnedHours is null ? NotificationTexts.MissedChargeReturned : NotificationTexts.MissedHoursReturned,
            domainEvent.OccurredOnUtc,
            cancellationToken,
            lesson.LocalStart,
            domainEvent.ReturnedHours);
    }
}
