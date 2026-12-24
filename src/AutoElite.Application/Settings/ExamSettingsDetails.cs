namespace AutoElite.Application.Settings;

/// <summary>
/// The section «Admission and exams» of the settings: the conditions of admission to the internal exam, its retakes,
/// the medical certificate, the completion of the contract and the rules of the exam in the traffic police.
/// </summary>
/// <param name="Admission">The conditions of admission.</param>
/// <param name="NotAdmittedPolicy">What happens when a student who is not admitted comes to the internal exam.</param>
/// <param name="FreeExamRetakes">How many retakes of each part are free.</param>
/// <param name="ExamRetakeServiceId">The service charged for a paid retake, if any.</param>
/// <param name="MedicalCertificateReminderDays">Days before the medical certificate ends to remind; 0 is off.</param>
/// <param name="ContractCompletion">When a contract is completed.</param>
/// <param name="StudentsMayReportStateExam">Whether students may report their attempts in the traffic police.</param>
/// <param name="StateExam">The rules of the exam in the traffic police.</param>
/// <param name="TheoryExamMinutes">How long a new theory exam lasts, in minutes.</param>
/// <param name="PracticeExamMinutes">How long a new practice exam lasts, in minutes.</param>
public sealed record ExamSettingsDetails(
    AdmissionRules Admission,
    NotAdmittedPolicy NotAdmittedPolicy,
    int FreeExamRetakes,
    Guid? ExamRetakeServiceId,
    int MedicalCertificateReminderDays,
    ContractCompletionMode ContractCompletion,
    bool StudentsMayReportStateExam,
    StateExamRules StateExam,
    int TheoryExamMinutes,
    int PracticeExamMinutes)
{
    /// <summary>Copies the values of the settings record.</summary>
    /// <param name="settings">The settings record.</param>
    public static ExamSettingsDetails From(SchoolSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return new ExamSettingsDetails(
            settings.AdmissionRules,
            settings.NotAdmittedPolicy,
            settings.FreeExamRetakes,
            settings.ExamRetakeServiceId,
            settings.MedicalCertificateReminderDays,
            settings.ContractCompletion,
            settings.StudentsMayReportStateExam,
            settings.StateExamRules,
            settings.TheoryExamMinutes,
            settings.PracticeExamMinutes);
    }
}
