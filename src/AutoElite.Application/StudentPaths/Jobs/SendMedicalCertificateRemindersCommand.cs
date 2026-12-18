using AutoElite.Application.Common.Localization;
using AutoElite.Application.Contracts;
using AutoElite.Application.Notifications;
using AutoElite.Application.Settings;

namespace AutoElite.Application.StudentPaths.Jobs;

/// <summary>
/// Reminds students with an active contract, and their curators, that the medical certificate ends, as many days
/// before as the school settings say.
/// </summary>
/// <remarks>
/// A scheduled job sends it every hour; reminders go out from the morning of the branch's day, a student is reminded
/// once per certificate, and a new certificate starts over. Runs must not overlap.
/// </remarks>
[SystemRequest]
public sealed record SendMedicalCertificateRemindersCommand : ICommand;

/// <summary>Finds the certificates that end soon and notifies the student and the curators.</summary>
internal sealed class SendMedicalCertificateRemindersCommandHandler(
    SchoolSettingsProvider settingsProvider,
    IStudentPathReader reader,
    IRepository<User> userRepository,
    IContractRepository contractRepository,
    LocalTimes localTimes,
    Notifier notifier,
    TimeProvider timeProvider) : ICommandHandler<SendMedicalCertificateRemindersCommand>
{
    /// <summary>The hour of the branch's day from which reminders go out.</summary>
    public const int MorningHour = 9;

    /// <inheritdoc />
    public async Task<Result> Handle(SendMedicalCertificateRemindersCommand command, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        if (settings.MedicalCertificateReminderDays <= 0)
            return Result.Success();

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        // A day of slack covers branches ahead of UTC; the window is checked again on the student's own day.
        var endsBy = DateOnly.FromDateTime(utcNow).AddDays(settings.MedicalCertificateReminderDays + 1);
        foreach (var studentId in await reader.GetStudentsWithMedicalCertificateEndingAsync(endsBy, cancellationToken))
        {
            var student = await userRepository.GetByIdAsync(studentId, cancellationToken);
            if (student?.MedicalCertificate is not { } certificate)
                continue;

            var localNow = await localTimes.ToLocalAsync(utcNow, student.BranchId, cancellationToken);
            if (localNow.Hour < MorningHour)
                continue;

            var today = DateOnly.FromDateTime(localNow);
            var windowStart = certificate.ValidUntil.AddDays(-settings.MedicalCertificateReminderDays);
            if (today < windowStart || student.MedicalCertificateRemindedOn >= windowStart)
                continue;

            student.RecordMedicalCertificateReminder(today);
            var subject = EntityReference.Create(EntityKind.User, student.Id).Value;
            await notifier.NotifyAsync(
                student.Id, NotificationType.MedicalCertificateExpiring, subject, NotificationTexts.MedicalCertificateEnds, utcNow,
                cancellationToken, certificate.ValidUntil);

            var contracts = await contractRepository.GetOpenOfStudentAsync(student.Id, cancellationToken);
            var curators = contracts
                .Where(contract => contract.Status == ContractStatus.Active)
                .Select(contract => contract.CuratorId)
                .OfType<Guid>();
            await notifier.NotifyAllAsync(
                curators, NotificationType.MedicalCertificateExpiring, subject, NotificationTexts.MedicalCertificateEndsCurator, utcNow,
                cancellationToken, student.FullName.ToString(), certificate.ValidUntil);
        }

        return Result.Success();
    }
}
