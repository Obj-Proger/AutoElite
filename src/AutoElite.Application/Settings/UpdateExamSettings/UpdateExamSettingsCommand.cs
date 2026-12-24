using AutoElite.Application.Pricing;

namespace AutoElite.Application.Settings.UpdateExamSettings;

/// <summary>Changes the section «Admission and exams».</summary>
/// <param name="Admission">The conditions of admission to the internal exam.</param>
/// <param name="NotAdmittedPolicy">What happens when a student who is not admitted comes to the internal exam.</param>
/// <param name="FreeExamRetakes">How many retakes of each part are free, from 0 to 10.</param>
/// <param name="ExamRetakeServiceId">The service charged for a paid retake; empty not to charge.</param>
/// <param name="MedicalCertificateReminderDays">Days before the medical certificate ends to remind, from 0 (off) to 90.</param>
/// <param name="ContractCompletion">When a contract is completed.</param>
/// <param name="StudentsMayReportStateExam">Whether students may report their attempts in the traffic police.</param>
/// <param name="StateExam">The rules of the exam in the traffic police.</param>
/// <param name="TheoryExamMinutes">How long a new theory exam lasts, from 10 to 600 minutes; empty to leave as it is.</param>
/// <param name="PracticeExamMinutes">How long a new practice exam lasts; empty to leave as it is.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateExamSettingsCommand(
    AdmissionRules Admission,
    NotAdmittedPolicy NotAdmittedPolicy,
    int FreeExamRetakes,
    Guid? ExamRetakeServiceId,
    int MedicalCertificateReminderDays,
    ContractCompletionMode ContractCompletion,
    bool StudentsMayReportStateExam,
    StateExamRules StateExam,
    int? TheoryExamMinutes = null,
    int? PracticeExamMinutes = null) : ICommand;

/// <summary>Checks that the retake service is offered and updates the settings; the stages follow at the next refresh.</summary>
internal sealed class UpdateExamSettingsCommandHandler(
    SchoolSettingsProvider settingsProvider, IAdditionalServiceRepository serviceRepository)
    : ICommandHandler<UpdateExamSettingsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateExamSettingsCommand command, CancellationToken cancellationToken)
    {
        if (command.ExamRetakeServiceId is { } serviceId && serviceId != Guid.Empty)
        {
            var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
            if (service is null)
                return Result.Failure(ApplicationErrors.NotFound<AdditionalService>());

            if (service.IsHidden)
                return Result.Failure(ApplicationErrors.StudentPath.ExamRetakeServiceHidden);
        }

        var settings = await settingsProvider.GetAsync(cancellationToken);

        var durationResult = settings.UpdateExamDurations(
            command.TheoryExamMinutes ?? settings.TheoryExamMinutes, command.PracticeExamMinutes ?? settings.PracticeExamMinutes);
        if (durationResult.IsFailure)
            return durationResult;

        return settings.UpdateExams(
            command.Admission ?? AdmissionRules.Default,
            command.NotAdmittedPolicy,
            command.FreeExamRetakes,
            command.ExamRetakeServiceId,
            command.MedicalCertificateReminderDays,
            command.ContractCompletion,
            command.StudentsMayReportStateExam,
            command.StateExam ?? StateExamRules.Default);
    }
}
